using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Yggdrasil.Baker.Json;
using Yggdrasil.Baker.Rules;
using Yggdrasil.Main;
using static Yggdrasil.Baker.Json.GameJsonUtils;
using static Yggdrasil.Baker.Json.HardToScoutJsonUtils;
using static Yggdrasil.Baker.Json.LocationJsonUtils;
using static Yggdrasil.Baker.Json.LocationProgressionJsonUtils;
using static Yggdrasil.Baker.Json.MonsterJsonUtils;
using static Yggdrasil.Baker.Json.MonsterLocationJsonUtils;
using static Yggdrasil.Baker.Json.MonsterSynthesisJsonUtils;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverIndexUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Tests
{
    /// <summary>
    /// The Solver against everything that can be said about its answers: what two searches that know nothing of it come up with, and what has to hold between its answers to inputs
    /// that have something to do with each other, whatever those answers are. The games and inputs are made up at random, of every shape that could be thought of,
    /// because an exactness test is only as good as its games: both bugs that the Solver's searches have had were in games of a kind that the tests did not have.
    ///
    /// Every game is made from a seed and a number of its own, so a failure names what to run again (see RunFuzz).
    /// </summary>
    public sealed partial class SolverTests
    {
        /// <summary>
        /// What ExhaustivePlansWithin returns when the question is too big for it.
        /// </summary>
        private const int Unknown = int.MinValue;

        private const int FuzzMaxCost = 60;

        /// <summary>
        /// Counts what the checks got to see, so that a test can tell whether its games still are what they were meant to be.
        /// </summary>
        private sealed class FuzzTally
        {
            public int Queries;
            public int Compared;
            public int BruteForced;
            public int Impossible;
            public int LongPlans;
            public int Shortened;
            public int Followed;
            public int Unproven;
            public int LargeGames;
            public int ProvenAlone;
            public int Capped;
        }

        /// <summary>
        /// A made up game of a random shape. Where CreateRandomGame makes games of one kind, this one draws the kind as well: how many Monsters, families, ranks and locations there are,
        /// how much can be scouted and where, how many recipes there are for how many Monsters, and how many of them take four Monsters, two of one Monster, or any Monster of a family.
        /// Small games are the most common, because those are what the searches that the Solver is compared with can do. Returns the shape in words too.
        /// </summary>
        private static GameData CreateFuzzGame(Random random, out string shape, out int levels)
        {
            static int Placeholder(int family, int rank) => 1000 + (family * 10) + rank;
            static int Pick(Random random, params int[] values) => values[random.Next(values.Length)];

            bool large = random.Next(100) < 12;
            int monsterCount = large ? random.Next(18, 41) : random.Next(4, 15);
            int familyCount = random.Next(1, 5);
            int rankCount = random.Next(1, 5);
            int levelCount = random.Next(1, 5);
            int scoutChance = Pick(random, 0, 5, 15, 30, 50, 80, 100);
            int hardChance = Pick(random, 0, 0, 25, 60);
            int grandparentChance = Pick(random, 0, 12, 12, 40);
            int pairChance = Pick(random, 0, 0, 30, 70);
            int familyChance = Pick(random, 0, 30, 30, 60);
            int repeatChance = Pick(random, 0, 0, 40);
            int synthCount = random.Next(Math.Max(1, monsterCount / 2), monsterCount * Pick(random, 1, 2, 4) + 1);
            // In some games only a few Monsters can be made at all, so that those have many recipes each, as the Monsters of the real games do.
            int resultCount = random.Next(100) < 30 ? random.Next(1, Math.Max(2, monsterCount / 3)) : monsterCount;
            // In most games the Monsters are in layers, as in the real games: the first few can be scouted, and every other one has a recipe out of Monsters before it.
            // That is what makes plans long, which recipes at random hardly ever do. How far back a recipe reaches decides how long: the nearer, the deeper the plan.
            int baseCount = random.Next(100) < 65 ? random.Next(1, Math.Max(2, monsterCount / 3) + 1) : 0;
            int reach = Pick(random, 2, 3, 5, monsterCount);
            levels = levelCount;
            shape = $"{monsterCount} monsters, {familyCount} families, {rankCount} ranks, {levelCount} levels, scout {scoutChance}%, hard {hardChance}%, {synthCount} recipes for {resultCount} monsters, "
                + $"four {grandparentChance}%, pairs {pairChance}%, family {familyChance}%, repeats {repeatChance}%, layers on {baseCount} with reach {reach}";

            List<MonsterJson> monstersJson = [];
            List<MonsterLocationJson> monsterLocationsJson = [];
            List<HardToScoutJson> hardToScoutJson = [];
            for (int i = 0; i < monsterCount; i++)
            {
                string name = $"M{i}";
                monstersJson.Add(new MonsterJson(i + 1, random.Next(1, familyCount + 1), random.Next(1, rankCount + 1), i + 1, name, name, null));
                if (i < baseCount || random.Next(100) < scoutChance)
                {
                    monsterLocationsJson.Add(new MonsterLocationJson(i + 1, i + 1, random.Next(1, levelCount + 1), null, null, null, null, false, null));
                    if (random.Next(100) < hardChance)
                    {
                        hardToScoutJson.Add(new HardToScoutJson(name));
                    }
                }
            }
            for (int family = 1; family <= familyCount; family++)
            {
                for (int rank = 1; rank <= rankCount; rank++)
                {
                    monstersJson.Add(new MonsterJson(Placeholder(family, rank), family, rank, null, $"{(FamilyType)family} Family ({(RankType)rank})", $"family-{family}-{rank}", null));
                }
            }

            int Monster() => random.Next(monsterCount) + 1;
            int Ingredient() => random.Next(100) < familyChance ? Placeholder(random.Next(familyCount) + 1, random.Next(rankCount) + 1) : Monster();

            List<MonsterSynthesisJson> synthesesJson = [];
            void AddRecipe(int result, Func<int> monster, Func<int> ingredient)
            {
                if (random.Next(100) < grandparentChance)
                {
                    int[] four = new int[4];
                    for (int k = 0; k < 4; k++)
                    {
                        four[k] = k > 0 && random.Next(100) < repeatChance ? four[random.Next(k)] : monster();
                    }
                    synthesesJson.Add(new MonsterSynthesisJson(synthesesJson.Count + 1, result, null, null, four[0], four[1], four[2], four[3]));
                }
                else
                {
                    int parent1 = ingredient();
                    int parent2 = random.Next(100) < pairChance ? parent1 : ingredient();
                    synthesesJson.Add(new MonsterSynthesisJson(synthesesJson.Count + 1, result, parent1, parent2, null, null, null, null));
                }
            }
            for (int i = baseCount; baseCount > 0 && i < monsterCount; i++)
            {
                int Before() => random.Next(Math.Max(0, i - reach), i) + 1;
                AddRecipe(i + 1, Before, Before);
            }
            for (int i = 0; i < synthCount; i++)
            {
                AddRecipe(random.Next(resultCount) + 1, Monster, Ingredient);
            }

            List<LocationJson> locationsJson = [];
            List<LocationProgression> locationProgressionsJson = [];
            for (int level = 0; level < levelCount; level++)
            {
                locationsJson.Add(new LocationJson(level + 1, $"L{level}", $"l{level}"));
                locationProgressionsJson.Add(new LocationProgression($"L{level}", level + 1));
            }
            return GameDataBuilder.Build(Game.Dqm3, new GameJson(monstersJson, synthesesJson, monsterLocationsJson, locationsJson, locationProgressionsJson, [], [], [], [], [], [], hardToScoutJson));
        }

        /// <summary>
        /// ExhaustivePlans, for inputs of which it is not known beforehand whether it can do them: Unknown if it would have to keep more than maxPlans plans or try more than maxWork combinations.
        /// </summary>
        private static int ExhaustivePlansWithin(GameData gameData, Dictionary<Monster, int> inventory, Monster target, int progressLevel, int maxCost, int maxPlans, long maxWork)
        {
            int monsterCount = gameData.MonsterIdToMonster.Length;
            int[] owned = new int[monsterCount];
            foreach ((Monster monster, int count) in inventory)
            {
                owned[monster.ID] = count;
            }
            // Only the Monsters that the player owns matter to what a plan takes from the inventory.
            int[] ownedIds = Enumerable.Range(0, monsterCount).Where(id => owned[id] > 0).ToArray();
            int[] slotOf = new int[monsterCount];
            Array.Fill(slotOf, -1);
            for (int slot = 0; slot < ownedIds.Length; slot++)
            {
                slotOf[ownedIds[slot]] = slot;
            }

            List<(int Cost, int[] Used)>[] plans = new List<(int Cost, int[] Used)>[monsterCount];
            foreach (Monster monster in gameData.MonsterIdToMonster)
            {
                plans[monster.ID] = [];
                if (owned[monster.ID] > 0)
                {
                    int[] used = new int[ownedIds.Length];
                    used[slotOf[monster.ID]] = 1;
                    plans[monster.ID].Add((0, used));
                }
                if (Enum.GetValues<AcquireType>().Any(acquireType => CanAcquire(gameData, monster, acquireType, progressLevel)))
                {
                    plans[monster.ID].Add((1, new int[ownedIds.Length]));
                }
            }
            List<(int Result, int[] Ingredients)> synths = gameData.SynthIdToSynth
                .Select(synth => (synth.Result.ID, synth.GetIngredients().Select(monster => monster.ID).ToArray()))
                .ToList();

            static bool NoWorse((int Cost, int[] Used) a, (int Cost, int[] Used) b)
            {
                if (a.Cost > b.Cost)
                {
                    return false;
                }
                for (int i = 0; i < a.Used.Length; i++)
                {
                    if (a.Used[i] > b.Used[i])
                    {
                        return false;
                    }
                }
                return true;
            }

            long work = 0;
            int kept = plans.Sum(list => list.Count);
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach ((int result, int[] ingredients) in synths)
                {
                    List<(int Cost, int[] Used)> combinations = [(1, new int[ownedIds.Length])];
                    foreach (int ingredient in ingredients)
                    {
                        List<(int Cost, int[] Used)> extended = [];
                        foreach ((int cost, int[] used) in combinations)
                        {
                            foreach ((int planCost, int[] planUsed) in plans[ingredient])
                            {
                                if (++work > maxWork)
                                {
                                    return Unknown;
                                }
                                if (cost + planCost > maxCost)
                                {
                                    continue;
                                }
                                int[] total = new int[used.Length];
                                bool fits = true;
                                for (int i = 0; i < total.Length && fits; i++)
                                {
                                    total[i] = used[i] + planUsed[i];
                                    fits = total[i] <= owned[ownedIds[i]];
                                }
                                if (fits)
                                {
                                    extended.Add((cost + planCost, total));
                                }
                            }
                        }
                        combinations = extended;
                    }
                    foreach ((int Cost, int[] Used) combination in combinations)
                    {
                        work += plans[result].Count;
                        if (!plans[result].Any(plan => NoWorse(plan, combination)))
                        {
                            kept -= plans[result].RemoveAll(plan => NoWorse(combination, plan));
                            plans[result].Add(combination);
                            kept++;
                            changed = true;
                            if (kept > maxPlans)
                            {
                                return Unknown;
                            }
                        }
                    }
                }
            }
            return plans[target.ID].Count == 0 ? -1 : plans[target.ID].Min(plan => plan.Cost);
        }

        /// <summary>
        /// A random inventory: mostly a few Monsters of a few kinds, now and then many of a kind, and rarely more than any plan could use.
        /// </summary>
        private static Dictionary<Monster, int> CreateFuzzInventory(Random random, Monster[] monsters, int maxKinds)
        {
            Dictionary<Monster, int> inventory = [];
            int kinds = random.Next(0, maxKinds + 1);
            for (int i = 0; i < kinds; i++)
            {
                int roll = random.Next(100);
                int count = roll < 40 ? 1 : roll < 65 ? 2 : roll < 80 ? 3 : roll < 95 ? random.Next(4, 10) : roll < 99 ? 50 : 100_000;
                inventory[monsters[random.Next(monsters.Length)]] = count;
            }
            return inventory;
        }

        /// <summary>
        /// Everything that is checked about one input. See TestSolveFuzz for the list.
        /// </summary>
        private static void CheckQuery(GameData gameData, Dictionary<Monster, int> inventory, Monster target, int progressLevel, int levels, bool small, bool oracles, long searchLimitPerSearch, Random random, FuzzTally tally, string description)
        {
            Monster[] monsters = gameData.MonsterIdToMonster;
            bool owned = inventory.GetValueOrDefault(target) > 0;
            bool Acquirable(Monster monster) => Enum.GetValues<AcquireType>().Any(acquireType => CanAcquire(gameData, monster, acquireType, progressLevel));

            Solution exact = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue);
            Assert.IsTrue(exact.IsShortest, description);
            int length = exact.Actions.Count;
            Interlocked.Increment(ref tally.Queries);
            if (length > 0)
            {
                AssertPlanWorks(gameData, inventory, target, progressLevel, exact.Actions);
                Assert.IsFalse(owned, description);
            }

            // 1. The searches that know nothing of the Solver.
            if (!owned)
            {
                int expected = oracles ? ExhaustivePlansWithin(gameData, inventory, target, progressLevel, FuzzMaxCost, small ? 4000 : 1500, small ? 3_000_000 : 1_000_000) : Unknown;
                if (expected != Unknown)
                {
                    if (expected < 0)
                    {
                        Assert.IsTrue(length == 0 || length > FuzzMaxCost, $"{description}: the exhaustive search finds no plan of at most {FuzzMaxCost} actions, the Solver one of {length}");
                    }
                    else
                    {
                        Assert.AreEqual(expected, length, $"{description}: exhaustive search");
                    }
                    Interlocked.Increment(ref tally.Compared);
                }
                if (oracles && monsters.Length <= 9 && inventory.Values.All(count => count < 200))
                {
                    const int MaxDepth = 5;
                    int brute = BruteForce(gameData, HardMonsters.GetSyntheses(gameData.SolverIndex), inventory, target, progressLevel, MaxDepth);
                    if (brute < 0)
                    {
                        Assert.IsTrue(length == 0 || length > MaxDepth, $"{description}: brute force finds no plan of at most {MaxDepth} actions, the Solver one of {length}");
                    }
                    else
                    {
                        Assert.AreEqual(brute, length, $"{description}: brute force");
                    }
                    Interlocked.Increment(ref tally.BruteForced);
                }
                Interlocked.Add(ref tally.Impossible, length == 0 ? 1 : 0);
                Interlocked.Add(ref tally.LongPlans, length >= 10 ? 1 : 0);
                int scratchCost = gameData.SolverIndex.ScratchCosts[progressLevel][target.ID];
                Assert.IsTrue(scratchCost > MaxPlanLength ? true : length > 0 && length <= scratchCost, $"{description}: longer than the from-scratch plan");
                Assert.IsLessThanOrEqualTo(MaxPlanLength, length, description);
                Interlocked.Add(ref tally.Shortened, length > 0 && length < scratchCost ? 1 : 0);
            }

            // 2. Every way to solve gives a plan of the same length, and proves it. In a large game a search on its own may give up first.
            foreach (ExactSearch exactSearch in new[] { ExactSearch.Both, ExactSearch.Labels, ExactSearch.WideLabels, ExactSearch.Counts, ExactSearch.Cuts, ExactSearch.BrokenCounts })
            {
                Solution other = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimitPerSearch, exactSearch);
                if (searchLimitPerSearch == long.MaxValue)
                {
                    // A search without a limit ends with its proof, unless the label search was left alone with costs that are beyond it, and then it says so.
                    Assert.IsTrue(other.IsShortest || (other.LabelsCapped && exactSearch != ExactSearch.Both), $"{description}, {exactSearch}");
                    Interlocked.Add(ref tally.Capped, other.IsShortest ? 0 : 1);
                }
                Interlocked.Add(ref tally.ProvenAlone, other.IsShortest && exactSearch != ExactSearch.Both ? 1 : 0);
                if (other.IsShortest)
                {
                    Assert.HasCount(length, other.Actions, $"{description}, {exactSearch}");
                }
                else
                {
                    Assert.IsTrue(other.Actions.Count == 0 ? true : length > 0 && other.Actions.Count >= length, $"{description}, {exactSearch}: an unproven plan that is shorter than the shortest");
                    Interlocked.Increment(ref tally.Unproven);
                }
                if (other.Actions.Count > 0)
                {
                    AssertPlanWorks(gameData, inventory, target, progressLevel, other.Actions);
                }
            }

            // 3. A search limit only decides how hard the search tries, and knowing the length of the answer only ends the search sooner.
            foreach (long searchLimit in new long[] { 0, 1, 30, 600, 20_000 })
            {
                Solution limited = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimit);
                if (limited.Actions.Count > 0)
                {
                    AssertPlanWorks(gameData, inventory, target, progressLevel, limited.Actions);
                    Assert.IsTrue(length > 0 && limited.Actions.Count >= length, $"{description}, limit {searchLimit}: a plan of {limited.Actions.Count} where the shortest has {length}");
                }
                if (limited.IsShortest)
                {
                    Assert.HasCount(length, limited.Actions, $"{description}, limit {searchLimit}");
                }
                Interlocked.Add(ref tally.Unproven, limited.IsShortest ? 0 : 1);
                // (No plan is not a plan of no actions: where there is none, there is no length to know.)
                Solution known = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimit, length > 0 ? length : UnknownLength);
                CollectionAssert.AreEqual(limited.Actions, known.Actions, $"{description}, limit {searchLimit}, known length");
                Assert.AreEqual(limited.IsShortest || (length > 0 && limited.Actions.Count == length), known.IsShortest, $"{description}, limit {searchLimit}, known length");
            }
            // A length that is too short, or that no plan can have, changes nothing. (One that is too long is a promise that the caller did not keep.)
            foreach (int knownLength in new[] { length, length - 1, UnknownLength, -7, int.MaxValue })
            {
                if (knownLength == 0)
                {
                    continue;
                }
                Solution known = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue, knownLength);
                Assert.IsTrue(known.IsShortest, $"{description}, known length {knownLength}");
                CollectionAssert.AreEqual(exact.Actions, known.Actions, $"{description}, known length {knownLength}");
            }

            // 4. The same input gives the same output, and the order in which the inventory was put together is no input.
            CollectionAssert.AreEqual(exact.Actions, Solve(gameData, inventory, target, progressLevel), $"{description}: solved twice");
            Dictionary<Monster, int> reversed = new(inventory.Reverse());
            CollectionAssert.AreEqual(exact.Actions, Solve(gameData, reversed, target, progressLevel), $"{description}: inventory in another order");

            // 5. More to work with never makes a plan longer, and one more Monster that could have been acquired makes it at most one action shorter.
            if (!owned)
            {
                Monster extra = monsters[random.Next(monsters.Length)];
                if (extra != target)
                {
                    Dictionary<Monster, int> more = new(inventory);
                    more[extra] = more.GetValueOrDefault(extra) + 1;
                    Solution withMore = SolveWithLimit(gameData, more, target, progressLevel, long.MaxValue);
                    Assert.IsTrue(withMore.IsShortest, $"{description}, with one more {extra.Name}");
                    CheckNoLonger(length, withMore.Actions.Count, $"{description}, with one more {extra.Name}");
                    if (Acquirable(extra))
                    {
                        Assert.IsTrue(length == 0 ? withMore.Actions.Count == 0 : withMore.Actions.Count >= length - 1, $"{description}: {withMore.Actions.Count} actions with one more {extra.Name}, which can be acquired, and {length} without");
                    }
                }
                if (progressLevel + 1 < levels)
                {
                    Solution later = SolveWithLimit(gameData, inventory, target, progressLevel + 1, long.MaxValue);
                    Assert.IsTrue(later.IsShortest, $"{description}, a level later");
                    CheckNoLonger(length, later.Actions.Count, $"{description}, a level later");
                }

                // 6. Any one action gets the player at most one action closer.
                // (Most Syntheses take a Monster that the player does not have, which is found out before anything is counted: the real games have a hundred thousand of them.)
                List<Synthesis> possible = gameData.SynthIdToSynth
                    .Where(synth => synth.Result != target && synth.GetIngredients().All(inventory.ContainsKey) && synth.IngredientCounts().All(pair => inventory[pair.Key] >= pair.Value))
                    .ToList();
                if (possible.Count > 0)
                {
                    Synthesis synthesis = possible[random.Next(possible.Count)];
                    Dictionary<Monster, int> after = new(inventory);
                    Apply(after, new SynthAction(synthesis));
                    Solution then = SolveWithLimit(gameData, after, target, progressLevel, long.MaxValue);
                    Assert.IsTrue(then.IsShortest, $"{description}, after a synthesis of {synthesis.Result.Name}");
                    Assert.IsTrue(length == 0 ? then.Actions.Count == 0 : then.Actions.Count == 0 || then.Actions.Count >= length - 1, $"{description}: {then.Actions.Count} actions after a synthesis of {synthesis.Result.Name}, and {length} before");
                }
            }

            // 8. Syntheses come as early as they can: nothing is acquired while a Synthesis of the plan could be done with what the player has.
            if (length is > 0 and <= 400)
            {
                Dictionary<Monster, int> onHand = new(inventory);
                for (int i = 0; i < length; i++)
                {
                    if (exact.Actions[i] is AcquireAction)
                    {
                        for (int later = i + 1; later < length; later++)
                        {
                            if (exact.Actions[later] is SynthAction waiting)
                            {
                                Assert.IsFalse(
                                    waiting.Synthesis.GetIngredients().All(onHand.ContainsKey) && waiting.Synthesis.IngredientCounts().All(pair => onHand[pair.Key] >= pair.Value),
                                    $"{description}: action {i + 1} is {Describe(exact.Actions[i])}, while {Describe(waiting)} could be done");
                            }
                        }
                    }
                    Apply(onHand, exact.Actions[i]);
                }
            }

            // 7. What is left of a shortest plan after its first action is a shortest plan for the inventory as it is then.
            if (length is > 0 and <= 40)
            {
                Dictionary<Monster, int> current = new(inventory);
                List<GameAction> plan = exact.Actions;
                while (plan.Count > 0)
                {
                    string step = $"{description}, with {plan.Count} actions left, after {Describe(plan[0])}";
                    Apply(current, plan[0]);
                    Solution next = SolveWithLimit(gameData, current, target, progressLevel, long.MaxValue);
                    Assert.IsTrue(next.IsShortest, step);
                    Assert.HasCount(plan.Count - 1, next.Actions, step);
                    if (next.Actions.Count > 0)
                    {
                        AssertPlanWorks(gameData, current, target, progressLevel, next.Actions);
                    }
                    Solution known = SolveWithLimit(gameData, current, target, progressLevel, long.MaxValue, plan.Count - 1);
                    Assert.IsTrue(known.IsShortest, $"{step}, known length");
                    CollectionAssert.AreEqual(next.Actions, known.Actions, $"{step}, known length");
                    plan = next.Actions;
                    Interlocked.Increment(ref tally.Followed);
                }
                Assert.IsGreaterThan(0, current.GetValueOrDefault(target), description);
            }
        }

        /// <summary>
        /// A plan for an input that has all that another input has: no plan if there was none to begin with is fine, a longer one is not, and neither is none where there was one.
        /// </summary>
        private static void CheckNoLonger(int length, int lengthWithMore, string description)
        {
            if (length > 0)
            {
                Assert.IsTrue(lengthWithMore <= length, $"{description}: {lengthWithMore} actions, and {length} without");
            }
        }

        /// <summary>
        /// One game of the fuzz test, and a handful of inputs for it.
        /// </summary>
        private static void FuzzGame(int seed, int game, FuzzTally tally)
        {
            // Any seed will do: the product may wrap around.
            Random random = new(unchecked((seed * 1_000_003) + game));
            GameData gameData = CreateFuzzGame(random, out string shape, out int levels);
            Monster[] monsters = gameData.MonsterIdToMonster;
            bool small = monsters.Length <= 16;
            Interlocked.Add(ref tally.LargeGames, small ? 0 : 1);
            HardMonsters.AssertSynthesesDropped(gameData, $"seed {seed}, game {game}");
            for (int query = 0; query < 5; query++)
            {
                int progressLevel = random.Next(levels);
                Dictionary<Monster, int> inventory = CreateFuzzInventory(random, monsters, small ? 7 : 12);
                // The later Monsters of a game are the ones with the longer plans.
                Monster target = monsters[Math.Max(random.Next(monsters.Length), random.Next(monsters.Length))];
                string description = $"seed {seed}, game {game}, query {query} ({shape}): target {target.Name}, level {progressLevel}, inventory [{string.Join(", ", inventory.Select(pair => $"{pair.Key.Name} x{pair.Value}"))}]";
                try
                {
                    CheckQuery(gameData, inventory, target, progressLevel, levels, small, true, small ? long.MaxValue : 3_000_000, random, tally, description);
                }
                catch (Exception exception) when (exception is not AssertFailedException)
                {
                    throw new InvalidOperationException($"{description}: {exception.GetType().Name}: {exception.Message}", exception);
                }
            }
        }

        /// <summary>
        /// Runs games first .. first + count - 1 of a seed, several at a time, and returns what they got to see. Fails with the first few failures, each of which names its game.
        /// To look into one, run it on its own: RunFuzz(seed, game, 1).
        /// </summary>
        private static FuzzTally RunFuzz(int seed, int first, int count)
        {
            FuzzTally tally = new();
            List<string> failures = [];
            Parallel.For(first, first + count, game =>
            {
                try
                {
                    FuzzGame(seed, game, tally);
                }
                catch (Exception exception) when (exception is AssertFailedException or InvalidOperationException)
                {
                    lock (failures)
                    {
                        failures.Add(exception.Message);
                    }
                }
            });
            if (failures.Count > 0)
            {
                Assert.Fail($"{failures.Count} of {count} games failed. The first ones:\n{string.Join("\n\n", failures.Order(StringComparer.Ordinal).Take(5))}");
            }
            return tally;
        }



        /// <summary>
        /// Games of TestSolveFuzz that the Solver once got wrong, by seed and number, so that they are run every time and not only when a long run comes by them again.
        /// - 101, 680: the label search left out every plan whose cost with all slots empty was above the limit on plans, without a word, and went on to prove a longer plan
        ///   (LabelSearch.TooCostly). It took a plan of 20650 actions to get there, with Monsters in the inventory that are tens of thousands of actions each to make.
        /// - 101, 5888: a plan that makes a Monster out of a Monster of its own kind by a detour was counted for longer than its list of actions is, so that a caller who knew
        ///   the length of the shortest plan was not told that this was it (Take in SolveWithLimit).
        /// - 701, 1421 and 701, 5954: targets that cannot be made, in games where costs double from one Monster to the next. The label search on its own could not prove it:
        ///   the prices of the owned Monsters were so high that a recipe cost more than a cost can hold, which the search rightly did not trust, and it stopped there.
        ///   It now does such a search without prices (LabelSearch.PricesTooHigh).
        /// - 1200, 1577 and 1200, 5740: a wrong proof. A label search for plans below a goal came to a plan that cost more than the goal, which the prices had let through
        ///   (the threshold allows for every Monster that the player owns, and the plan took fewer). It dropped that plan without a word and reported that it had left nothing out,
        ///   which the Solver takes to mean that no plan is shorter than the one it has: 7 actions were proven where the shortest plan has 5 (LabelSearch.Run, where a label of the target is finished).
        ///   It takes a search that starts below the shortest plan before any search has found that plan, and the narrow label search nearly always has.
        ///   These two got there in the mode in which the label search takes over from a count search that gave up (ExactSearch.BrokenCounts), two games in 100000.
        /// </summary>
        [TestMethod]
        [DataRow(101, 680)]
        [DataRow(101, 5888)]
        [DataRow(701, 1421)]
        [DataRow(701, 5954)]
        [DataRow(1200, 1577)]
        [DataRow(1200, 5740)]
        public void TestSolveFuzzRegressions(int seed, int game)
        {
            FuzzTally tally = RunFuzz(seed, game, 1);
            Assert.AreEqual(5, tally.Queries);
        }

        /// <summary>
        /// A made up game of one chain: the first Monster can be scouted, and every other one is made from two of the one before it.
        /// So Monster n takes 2^(n + 1) - 1 actions from nothing, and each one can stand in for half of the next.
        /// </summary>
        private static GameData CreateChainGame(int monsterCount)
        {
            List<MonsterJson> monstersJson = [];
            List<MonsterSynthesisJson> synthesesJson = [];
            for (int i = 0; i < monsterCount; i++)
            {
                monstersJson.Add(new MonsterJson(i + 1, 1, 1, i + 1, $"M{i}", $"M{i}", null));
                if (i > 0)
                {
                    synthesesJson.Add(new MonsterSynthesisJson(i, i + 1, i, i, null, null, null, null));
                }
            }
            monstersJson.Add(new MonsterJson(1011, 1, 1, null, $"{(FamilyType)1} Family ({(RankType)1})", "family-1-1", null));
            List<MonsterLocationJson> monsterLocationsJson = [new(1, 1, 1, null, null, null, null, false, null)];
            return GameDataBuilder.Build(Game.Dqm3, new GameJson(monstersJson, synthesesJson, monsterLocationsJson, [new(1, "L0", "l0")], [new("L0", 1)], [], [], [], [], [], [], []));
        }

        /// <summary>
        /// A plan has at most MaxPlanLength actions, and a target that takes more is one that cannot be made, for every search alike: none of them returns a longer plan,
        /// and none of them says that there is no plan where there is one of that length. That used to depend on the search: one made a list of 68 million actions
        /// where the other found nothing, and both called it proven.
        /// </summary>
        [TestMethod]
        public void TestSolveMaxPlanLength()
        {
            Assert.AreEqual(262142, MaxPlanLength);
            GameData gameData = CreateChainGame(20);
            Monster[] monsters = gameData.MonsterIdToMonster;
            int[] scratchCosts = gameData.SolverIndex.ScratchCosts[0];
            Assert.AreEqual(131071, scratchCosts[16]);
            Assert.AreEqual(262143, scratchCosts[17]);

            void Check(Dictionary<Monster, int> inventory, Monster target, int expectedLength, string description)
            {
                foreach (ExactSearch exactSearch in new[] { ExactSearch.Both, ExactSearch.Labels, ExactSearch.WideLabels, ExactSearch.Counts, ExactSearch.Cuts, ExactSearch.BrokenCounts })
                {
                    Solution solution = SolveWithLimit(gameData, inventory, target, 0, long.MaxValue, exactSearch);
                    Assert.IsTrue(solution.IsShortest, $"{description}, {exactSearch}");
                    Assert.HasCount(expectedLength, solution.Actions, $"{description}, {exactSearch}");
                    if (expectedLength > 0)
                    {
                        AssertPlanWorks(gameData, inventory, target, 0, solution.Actions);
                    }
                }
            }

            Check([], monsters[16], 131071, "half the longest plan, from nothing");
            Check([], monsters[17], 0, "one action too many, from nothing");
            Check(new() { [monsters[0]] = 1 }, monsters[17], MaxPlanLength, "the longest plan there is");
            Check(new() { [monsters[0]] = 1 }, monsters[18], 0, "twice too long");
            // Out of reach from nothing by far, and within reach through the inventory: one of each of the three Monsters before it leaves one M16 to make.
            Check(new() { [monsters[18]] = 1, [monsters[17]] = 1, [monsters[16]] = 1 }, monsters[19], 131071 + 3, "within reach through the inventory");
            Check(new() { [monsters[18]] = 1, [monsters[17]] = 1 }, monsters[19], 0, "one M17 short: 262145 actions");
            // More of a Monster than any plan could use is no more than enough.
            Check(new() { [monsters[0]] = int.MaxValue, [monsters[3]] = 100_000 }, monsters[12], 511, "more than enough");
        }

        /// <summary>
        /// The one input that a search without a limit can end on without a proof: a plan whose label is more than the label search can hold, for a label search that is alone.
        ///
        /// The game has two chains in which costs double (X0 to X16 and Y0 to Y16, the first of each can be scouted), a Monster that is made from two X16 or from two Y16,
        /// and a third chain on top of that one (T0 to T11), so T11 takes 4096 of X16, at 131071 actions each. With 4095 of them and one Y16 owned, the last pair lacks one:
        /// an X16 or a Y16 has to be made. That is a plan of 135166 actions, well within what a plan can be, but its label costs what T11 costs with nothing owned,
        /// which is 2^29 actions and more than a label holds (LabelSearch.TooCostly). And the prices cannot settle it without a search, because one X16 and one Y16
        /// look like a pair to them.
        ///
        /// The count search proves the plan, alone or with the label search. The label search alone cannot, and has to say so: it used to leave such plans out without a word,
        /// with a limit that was a thousand times lower, and prove whatever was left. With 4093 X16 and three Y16, which comes to the same plan, what was left was a plan
        /// of 397308 actions, and that is what Solve returned, as the shortest plan there is.
        /// </summary>
        [TestMethod]
        public void TestSolveSaysWhenLabelsAreBeyondIt()
        {
            const int Depth = 16;
            const int Top = 11;
            List<MonsterJson> monstersJson = [];
            List<MonsterSynthesisJson> synthesesJson = [];
            int[] Chain(string name, int count)
            {
                int[] ids = new int[count];
                for (int i = 0; i < count; i++)
                {
                    ids[i] = monstersJson.Count + 1;
                    monstersJson.Add(new MonsterJson(ids[i], 1, 1, ids[i], $"{name}{i}", $"{name}{i}", null));
                }
                return ids;
            }
            void Pair(int result, int ingredient) => synthesesJson.Add(new MonsterSynthesisJson(synthesesJson.Count + 1, result, ingredient, ingredient, null, null, null, null));

            int[] xs = Chain("X", Depth + 1);
            int[] ys = Chain("Y", Depth + 1);
            int[] ts = Chain("T", Top + 1);
            for (int i = 1; i <= Depth; i++)
            {
                Pair(xs[i], xs[i - 1]);
                Pair(ys[i], ys[i - 1]);
            }
            Pair(ts[0], xs[Depth]);
            Pair(ts[0], ys[Depth]);
            for (int i = 1; i <= Top; i++)
            {
                Pair(ts[i], ts[i - 1]);
            }
            monstersJson.Add(new MonsterJson(1011, 1, 1, null, $"{(FamilyType)1} Family ({(RankType)1})", "family-1-1", null));
            List<MonsterLocationJson> monsterLocationsJson = [new(1, xs[0], 1, null, null, null, null, false, null), new(2, ys[0], 1, null, null, null, null, false, null)];
            GameData gameData = GameDataBuilder.Build(Game.Dqm3, new GameJson(monstersJson, synthesesJson, monsterLocationsJson, [new(1, "L0", "l0")], [new("L0", 1)], [], [], [], [], [], [], []));
            Monster[] monsters = gameData.MonsterIdToMonster;
            Monster x = monsters[xs[Depth] - 1];
            Monster y = monsters[ys[Depth] - 1];
            Monster target = monsters[ts[Top] - 1];
            int[] scratchCosts = gameData.SolverIndex.ScratchCosts[0];
            Assert.AreEqual(131071, scratchCosts[x.ID]);
            Assert.AreEqual((1 << 29) - 1, scratchCosts[target.ID]);

            // 2048 Syntheses of T0, 2047 for the chain above it, and an X16 from nothing.
            const int Length = 2048 + 2047 + 131071;
            foreach (int owned in new[] { 1, 3 })
            {
                Dictionary<Monster, int> inventory = new() { [x] = 4096 - owned, [y] = owned };
                foreach (ExactSearch exactSearch in new[] { ExactSearch.Both, ExactSearch.Counts, ExactSearch.Cuts })
                {
                    Solution solution = SolveWithLimit(gameData, inventory, target, 0, long.MaxValue, exactSearch);
                    Assert.IsTrue(solution.IsShortest, $"{owned} Y16, {exactSearch}");
                    Assert.IsFalse(solution.LabelsCapped, $"{owned} Y16, {exactSearch}");
                    Assert.HasCount(Length, solution.Actions, $"{owned} Y16, {exactSearch}");
                    AssertPlanWorks(gameData, inventory, target, 0, solution.Actions);
                }
                foreach (ExactSearch exactSearch in new[] { ExactSearch.Labels, ExactSearch.WideLabels, ExactSearch.BrokenCounts })
                {
                    Solution solution = SolveWithLimit(gameData, inventory, target, 0, long.MaxValue, exactSearch);
                    // Should the label search learn to do this one, then with the right answer.
                    Assert.IsTrue(solution.IsShortest ? solution.Actions.Count == Length : solution.LabelsCapped, $"{owned} Y16, {exactSearch}: {solution.Actions.Count} actions, proven: {solution.IsShortest}");
                    if (solution.Actions.Count > 0)
                    {
                        Assert.IsGreaterThanOrEqualTo(Length, solution.Actions.Count, $"{owned} Y16, {exactSearch}");
                        AssertPlanWorks(gameData, inventory, target, 0, solution.Actions);
                    }
                }
            }
        }

        /// <summary>
        /// Input that makes no sense gets an answer that does, and no exception: a target or an owned Monster that is not of this game, counts that are zero, negative
        /// or more than there could ever be, a progress level that is no level, a known length that no plan has, a search limit of nothing, and a game without locations.
        /// (What the Solver does refuse is a missing argument and a negative search limit: see TestSolveWithLimit.)
        /// </summary>
        [TestMethod]
        public void TestSolveToleratesOddInput()
        {
            GameData gameData = GetData(Game.Dqm3);
            GameData otherGame = GetData(Game.Dqm4);
            Monster[] monsters = gameData.MonsterIdToMonster;
            int lastLevel = gameData.Locations.Length - 1;
            Monster kingSlime = gameData.MonsterNameToMonster["King Slime"];
            Monster stranger = otherGame.MonsterIdToMonster[^1];
            Assert.IsGreaterThanOrEqualTo(monsters.Length, stranger.ID);

            // A Monster that this game does not have cannot be made, and owning one changes nothing.
            Solution none = SolveWithLimit(gameData, [], stranger, lastLevel, long.MaxValue);
            Assert.IsEmpty(none.Actions);
            Assert.IsTrue(none.IsShortest);
            List<GameAction> plain = Solve(gameData, [], kingSlime, lastLevel);
            Assert.IsNotEmpty(plain);
            Dictionary<Monster, int> odd = new() { [stranger] = 5, [monsters[3]] = 0, [monsters[4]] = -1, [monsters[5]] = int.MinValue };
            CollectionAssert.AreEqual(plain, Solve(gameData, odd, kingSlime, lastLevel));

            // A level that is no level is the nearest one that is.
            CollectionAssert.AreEqual(Solve(gameData, [], kingSlime, 0), Solve(gameData, [], kingSlime, int.MinValue));
            CollectionAssert.AreEqual(plain, Solve(gameData, [], kingSlime, int.MaxValue));

            // More of everything than there could ever be is enough of everything: one Synthesis.
            Dictionary<Monster, int> everything = [];
            foreach (Monster monster in monsters)
            {
                if (monster != kingSlime)
                {
                    everything[monster] = int.MaxValue;
                }
            }
            foreach (ExactSearch exactSearch in new[] { ExactSearch.Both, ExactSearch.Labels, ExactSearch.WideLabels, ExactSearch.Counts, ExactSearch.Cuts, ExactSearch.BrokenCounts })
            {
                Solution one = SolveWithLimit(gameData, everything, kingSlime, 0, long.MaxValue, exactSearch);
                Assert.HasCount(1, one.Actions, $"{exactSearch}");
                Assert.IsTrue(one.IsShortest, $"{exactSearch}");
                AssertPlanWorks(gameData, everything, kingSlime, 0, one.Actions);
            }

            // A length that no plan has is no length at all, and a search that may not search still has a plan that works.
            foreach (int knownLength in new[] { -1, int.MinValue, int.MaxValue, MaxPlanLength + 1 })
            {
                Solution solution = SolveWithLimit(gameData, new() { [monsters[7]] = 2 }, kingSlime, lastLevel, long.MaxValue, knownLength);
                Assert.IsTrue(solution.IsShortest);
                Assert.HasCount(Solve(gameData, new() { [monsters[7]] = 2 }, kingSlime, lastLevel).Count, solution.Actions);
            }
            Dictionary<Monster, int> some = new() { [monsters[10]] = 3, [monsters[40]] = 2, [monsters[90]] = 1, [monsters[200]] = 4 };
            Monster corvus = gameData.MonsterNameToMonster["Corvus"];
            Solution unsearched = SolveWithLimit(gameData, some, corvus, lastLevel, 0);
            Assert.IsNotEmpty(unsearched.Actions);
            AssertPlanWorks(gameData, some, corvus, lastLevel, unsearched.Actions);
            Assert.IsGreaterThanOrEqualTo(Solve(gameData, some, corvus, lastLevel).Count, unsearched.Actions.Count);

            // A game without a single location has nowhere to get a Monster from.
            List<MonsterJson> monstersJson = [new(1, 1, 1, 1, "M0", "M0", null), new(2, 1, 1, 2, "M1", "M1", null), new(1011, 1, 1, null, $"{(FamilyType)1} Family ({(RankType)1})", "family-1-1", null)];
            GameData nowhere = GameDataBuilder.Build(Game.Dqm3, new GameJson(monstersJson, [new(1, 2, 1, 1, null, null, null, null)], [], [], [], [], [], [], [], [], [], []));
            Solution stuck = SolveWithLimit(nowhere, [], nowhere.MonsterIdToMonster[1], 0, long.MaxValue);
            Assert.IsEmpty(stuck.Actions);
            Assert.IsTrue(stuck.IsShortest);
            Assert.IsEmpty(SolveWithLimit(nowhere, new() { [nowhere.MonsterIdToMonster[0]] = 2 }, nowhere.MonsterIdToMonster[1], 0, long.MaxValue).Actions);
            PlannerUtils.PlanResponse response = PlannerUtils.Plan(nowhere, new PlannerUtils.PlanRequest(Game.Dqm3, 0, 1, [0], [2], long.MaxValue));
            Assert.IsEmpty(response.Steps);

            // A request that came in as json can lack its lists, and have a limit below zero.
            PlannerUtils.PlanResponse bare = PlannerUtils.Plan(gameData, new PlannerUtils.PlanRequest(Game.Dqm3, lastLevel, kingSlime.ID, null!, null!, -5));
            Assert.HasCount(plain.Count, bare.Steps);
            PlannerUtils.PlanResponse uneven = PlannerUtils.Plan(gameData, new PlannerUtils.PlanRequest(Game.Dqm3, lastLevel, kingSlime.ID, [1, 2, 3, int.MaxValue, int.MinValue], [1], long.MaxValue, int.MinValue));
            Assert.IsTrue(uneven.IsShortest);
            Assert.IsNotEmpty(uneven.Steps);
        }

        /// <summary>
        /// A made up game in which a plan is as deep as the game has Monsters: M0 can be scouted, and every other Monster is made from the one before it and an M0.
        /// There is a second way up, which only an inventory makes worthwhile: X is made from four M0, every Monster can also be made from the one before it and an X,
        /// and every seventh from the Monster four before it and three X.
        /// </summary>
        private static GameData CreateDeepGame(int monsterCount, out Monster x)
        {
            List<MonsterJson> monstersJson = [];
            List<MonsterSynthesisJson> synthesesJson = [];
            for (int i = 0; i <= monsterCount; i++)
            {
                string name = i == monsterCount ? "X" : $"M{i}";
                monstersJson.Add(new MonsterJson(i + 1, 1, 1, i + 1, name, name, null));
            }
            int xId = monsterCount + 1;
            synthesesJson.Add(new MonsterSynthesisJson(1, xId, null, null, 1, 1, 1, 1));
            for (int i = 1; i < monsterCount; i++)
            {
                synthesesJson.Add(new MonsterSynthesisJson(synthesesJson.Count + 1, i + 1, i, 1, null, null, null, null));
                synthesesJson.Add(new MonsterSynthesisJson(synthesesJson.Count + 1, i + 1, i, xId, null, null, null, null));
                if (i >= 4 && i % 7 == 0)
                {
                    synthesesJson.Add(new MonsterSynthesisJson(synthesesJson.Count + 1, i + 1, null, null, i - 3, xId, xId, xId));
                }
            }
            monstersJson.Add(new MonsterJson(monsterCount + 1000, 1, 1, null, $"{(FamilyType)1} Family ({(RankType)1})", "family-1-1", null));
            List<MonsterLocationJson> monsterLocationsJson = [new(1, 1, 1, null, null, null, null, false, null)];
            GameData gameData = GameDataBuilder.Build(Game.Dqm3, new GameJson(monstersJson, synthesesJson, monsterLocationsJson, [new(1, "L0", "l0")], [new("L0", 1)], [], [], [], [], [], [], []));
            x = gameData.MonsterIdToMonster[monsterCount];
            return gameData;
        }

        /// <summary>
        /// A plan can be thousands of Monsters deep, and the Solver follows it down without recursion: on a stack of a quarter of a megabyte, where a call per Monster of the plan
        /// would run out after two thousand of them. That ends the process, which nothing can catch, and it is what happened in a game that was one chain of ten thousand Monsters.
        /// The inventories are chosen so that every way of building a plan gets as deep as the game: from nothing, from the dive, and from the labels of the label search
        /// (the ones with X in them, where a plan that is better than the first one is only found by that search).
        ///
        /// The game is also too large for the count search, whose table grows with the square of the Monsters that it works on (ReducedSearch.MaxCountNodes).
        /// So every search mode has to come to its proof without it, and within a search limit that the count search would spend on its first step.
        /// </summary>
        [TestMethod]
        public void TestSolveDeepPlans()
        {
            const int MonsterCount = 3000;
            GameData gameData = CreateDeepGame(MonsterCount, out Monster x);
            Monster[] monsters = gameData.MonsterIdToMonster;
            Monster target = monsters[MonsterCount - 1];
            Assert.AreEqual((2 * MonsterCount) - 1, gameData.SolverIndex.ScratchCosts[0][target.ID]);
            (Dictionary<Monster, int> Inventory, int Length, string Description)[] cases =
            [
                ([], (2 * MonsterCount) - 1, "from nothing"),
                // Two times three X for four Monsters of the chain (7 actions less each), and one X in the place of an M0.
                (new() { [x] = 7 }, (2 * MonsterCount) - 1 - 15, "seven X"),
                // One time three X, and an X and two M0 in the place of an M0 each. With M0 in short supply, the labels go all the way down the chain.
                (new() { [x] = 4, [monsters[0]] = 2 }, (2 * MonsterCount) - 1 - 7 - 1 - 2, "four X and two M0"),
                // The chain starts a third of the way up. One time three X, two X and three M0 in the place of an M0 each.
                (new() { [x] = 5, [monsters[0]] = 3, [monsters[MonsterCount / 3]] = 1 }, (2 * (MonsterCount - 1 - (MonsterCount / 3))) - 7 - 2 - 3, "five X, three M0 and a Monster of the chain"),
            ];

            List<string> failures = [];
            Thread thread = new(
                () =>
                {
                    foreach ((Dictionary<Monster, int> inventory, int length, string description) in cases)
                    {
                        foreach (ExactSearch exactSearch in new[] { ExactSearch.Both, ExactSearch.Labels, ExactSearch.WideLabels, ExactSearch.Counts, ExactSearch.Cuts, ExactSearch.BrokenCounts })
                        {
                            Solution solution = SolveWithLimit(gameData, inventory, target, 0, 50_000_000, exactSearch);
                            if (!solution.IsShortest || solution.Actions.Count != length)
                            {
                                failures.Add($"{description}, {exactSearch}: {solution.Actions.Count} actions instead of {length}, proven: {solution.IsShortest}");
                            }
                        }
                    }
                },
                256 * 1024);
            thread.Start();
            thread.Join();
            Assert.IsEmpty(failures, string.Join("\n", failures));
            // The plans work, too. (One of each: the lists of the other modes are as long.)
            foreach ((Dictionary<Monster, int> inventory, int _, string _) in cases)
            {
                AssertPlanWorks(gameData, inventory, target, 0, Solve(gameData, inventory, target, 0));
            }
        }

        /// <summary>
        /// The checks of TestSolveFuzz that need no other search to compare with, on the real games: each of the Solver's searches on its own, what a search limit and a known length may change,
        /// that the same input gives the same output, what more Monsters, a later location or one more action may do to the length of a plan, and following the plan to its end.
        ///
        /// The two exact searches have nothing in common but the reduced graph that they work on, so that they agree, here on inputs that no other search can do, says something about both.
        /// Each of them gets a search limit on its own, because each has inputs that it cannot finish, and a plan that it proves has to be as long as the one that both prove together.
        ///
        /// YGGDRASIL_FUZZ=seed,first query,queries runs other queries, as for TestSolveFuzz, and YGGDRASIL_FUZZ_LIMIT sets the search limit that each search gets on its own.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, 61, 60, 20, 4)]
        [DataRow(Game.Dqm4, 62, 60, 20, 4)]
        [DataRow(Game.Dqm4, 63, 12, 60, 6)]
        public void TestSolveKeepsItsPromises(Game game, int seed, int queries, int maxKinds, int maxCount)
        {
            int first = 0;
            long searchLimitPerSearch = 300_000;
            string? campaign = Environment.GetEnvironmentVariable("YGGDRASIL_FUZZ");
            if (campaign != null)
            {
                int[] numbers = Array.ConvertAll(campaign.Split(','), text => int.Parse(text, CultureInfo.InvariantCulture));
                (seed, first, queries) = (numbers[0] + seed, numbers[1], numbers[2]);
                searchLimitPerSearch = long.Parse(Environment.GetEnvironmentVariable("YGGDRASIL_FUZZ_LIMIT") ?? "300000", CultureInfo.InvariantCulture);
            }
            GameData gameData = GetData(game);
            Monster[] monsters = gameData.MonsterIdToMonster;
            int levels = gameData.Locations.Length;
            FuzzTally tally = new();
            List<string> failures = [];
            Parallel.For(first, first + queries, query =>
            {
                Random random = new(unchecked((seed * 1_000_003) + query));
                int progressLevel = random.Next(levels);
                Dictionary<Monster, int> inventory = [];
                int kinds = random.Next(1, maxKinds + 1);
                for (int i = 0; i < kinds; i++)
                {
                    inventory[monsters[random.Next(monsters.Length)]] = random.Next(1, maxCount + 1);
                }
                Monster target = monsters[random.Next(monsters.Length)];
                string description = $"{game}, seed {seed}, query {query}: target {target.Name}, level {progressLevel}, inventory [{string.Join(", ", inventory.Select(pair => $"{pair.Key.Name} x{pair.Value}"))}]";
                try
                {
                    CheckQuery(gameData, inventory, target, progressLevel, levels, false, false, searchLimitPerSearch, random, tally, description);
                }
                catch (Exception exception)
                {
                    lock (failures)
                    {
                        failures.Add(exception is AssertFailedException ? exception.Message : $"{description}: {exception.GetType().Name}: {exception.Message}");
                    }
                }
            });
            Console.WriteLine($"{game}, seed {seed}, queries {first} to {first + queries - 1}: {tally.Queries} queries, {tally.Impossible} impossible, {tally.LongPlans} of 10 actions or more, {tally.Shortened} shortened by the inventory, "
                + $"{tally.Followed} actions followed, {tally.Unproven} unproven with a limit, {tally.ProvenAlone} proven by one search on its own");
            if (failures.Count > 0)
            {
                Assert.Fail($"{failures.Count} of {queries} queries failed. The first ones:\n{string.Join("\n\n", failures.Order(StringComparer.Ordinal).Take(5))}");
            }
            if (campaign == null)
            {
                Assert.IsGreaterThan(queries / 3, tally.Shortened);
                Assert.IsGreaterThan(queries * 2, tally.ProvenAlone);
                Assert.IsGreaterThan(queries, tally.Followed);
            }
        }

        /// <summary>
        /// Random inputs for random games of every shape (CreateFuzzGame), and for each of them everything that is known about the right answer (CheckQuery):
        /// 1. Two searches that have nothing in common with the Solver, or with each other, find a plan of the same length: ExhaustivePlans where it can, and BruteForce in the smallest games.
        /// 2. Each of the Solver's searches on its own finds a plan of that length too, and proves it (SolveEveryWay).
        /// 3. With a search limit the plan works, is never shorter than the shortest, and is the shortest where the Solver says so. Knowing the length changes nothing but the proof.
        /// 4. Solving twice gives the same plan, and so does an inventory that was put together in another order.
        /// 5. With one more Monster in the inventory, or one more location unlocked, the plan is not longer. With one more Monster that could have been acquired it is at most one action shorter.
        /// 6. After a Synthesis that the plan did not ask for, the plan is at most one action shorter.
        /// 7. After every action of the plan, what is left of it is as long as the shortest plan for the inventory as it is then.
        /// 8. Nothing is acquired at a moment at which a Synthesis of the plan could be done: Syntheses come as early as they can.
        /// No plan fails, in any of this: an exception fails the test like a wrong answer.
        ///
        /// The numbers at the end guard the games against turning into something that tests nothing.
        /// A longer run is a matter of an environment variable: YGGDRASIL_FUZZ=seed,first game,games runs those games instead (in Release, or it takes long: dotnet test -c Release --filter Name~Fuzz).
        /// </summary>
        [TestMethod]
        [DataRow(1, 0, 160)]
        [DataRow(2, 0, 160)]
        public void TestSolveFuzz(int seed, int first, int games)
        {
            string? campaign = Environment.GetEnvironmentVariable("YGGDRASIL_FUZZ");
            if (campaign != null)
            {
                int[] numbers = Array.ConvertAll(campaign.Split(','), text => int.Parse(text, CultureInfo.InvariantCulture));
                // Every row runs a part of its own of what was asked for.
                (seed, first, games) = (numbers[0] + seed - 1, numbers[1], numbers[2]);
            }
            FuzzTally tally = RunFuzz(seed, first, games);
            Console.WriteLine($"seed {seed}, games {first} to {first + games - 1}: {tally.Queries} queries, {tally.Compared} compared with the exhaustive search, {tally.BruteForced} with brute force, "
                + $"{tally.Impossible} impossible, {tally.LongPlans} of 10 actions or more, {tally.Shortened} shortened by the inventory, {tally.Followed} actions followed, {tally.Unproven} unproven with a limit, {tally.LargeGames} large games, {tally.Capped} searches on their own without a proof");
            if (campaign == null)
            {
                Assert.IsGreaterThan(games * 2, tally.Compared);
                Assert.IsGreaterThan(games / 2, tally.BruteForced);
                Assert.IsGreaterThan(games / 8, tally.Impossible);
                Assert.IsGreaterThan(games / 8, tally.LongPlans);
                Assert.IsGreaterThan(games / 2, tally.Shortened);
                Assert.IsGreaterThan(games * 4, tally.Followed);
                Assert.IsGreaterThan(games / 8, tally.Unproven);
                Assert.IsGreaterThan(games / 20, tally.LargeGames);
            }
            // A search on its own that ends without a proof (see CheckQuery) is a rare thing, in a sample of this size one that does not happen.
            Assert.IsLessThanOrEqualTo(games / 500, tally.Capped);
        }
    }
}
