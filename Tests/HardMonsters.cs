using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Yggdrasil.Baker.Rules;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverIndexUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Tests
{
    /// <summary>
    /// What the tests need to know about hard acquisitions and hard Monsters, worked out here in the plainest way there is, and not with the code that they check:
    /// the tests compare the two.
    ///
    /// A SolverIndex is only taken for its list of Syntheses. That is the index of a game, or the one from before the Syntheses were dropped that take hard Monsters without needing to
    /// (SolverIndexBuilder.Build with dropHardSyntheses false): what is left is checked against what was there.
    /// </summary>
    internal static class HardMonsters
    {
        /// <summary>
        /// How the Monster is acquired at a progress level, or null if it cannot be.
        /// </summary>
        public static AcquireType? Acquisition(GameData gameData, Monster monster, int progressLevel) => gameData.GetAcquireType(monster, progressLevel);

        /// <summary>
        /// True if the Monster can be acquired at the progress level, but only by a hard acquisition: an egg, special means, or scouting a Monster that is hard to scout.
        /// </summary>
        public static bool IsHardToAcquire(GameData gameData, Monster monster, int progressLevel) =>
            Acquisition(gameData, monster, progressLevel) is AcquireType acquireType && (acquireType != AcquireType.Scout || gameData.MonsterIdToIsHardToScout[monster.ID]);

        /// <summary>
        /// The Syntheses of an index, in their order: the IDs of the result and of the ingredients.
        /// </summary>
        public static List<(int Result, int[] Ingredients)> GetSyntheses(SolverIndex index)
        {
            List<(int Result, int[] Ingredients)> syntheses = new(index.SynthResults.Length);
            for (int synthId = 0; synthId < index.SynthResults.Length; synthId++)
            {
                int start = index.SynthIngredientStarts[synthId];
                int[] ingredients = new int[index.SynthIngredientStarts[synthId + 1] - start];
                for (int i = 0; i < ingredients.Length; i++)
                {
                    ingredients[i] = index.SynthIngredients[start + i];
                }
                syntheses.Add((index.SynthResults[synthId], ingredients));
            }
            return syntheses;
        }

        /// <summary>
        /// A Synthesis as one line of text, for comparing lists of them.
        /// </summary>
        public static string Describe((int Result, int[] Ingredients) synthesis) => $"{synthesis.Result} = {string.Join(" + ", synthesis.Ingredients)}";

        /// <summary>
        /// The hardness of every Monster: the fewest hard acquisitions that making it out of nothing takes, with every location unlocked.
        /// Found by going over all Syntheses again and again until nothing gets lower. Unobtainable for a Monster that cannot be made at all.
        /// </summary>
        public static int[] ComputeHardness(GameData gameData, List<(int Result, int[] Ingredients)> syntheses)
        {
            Monster[] monsters = gameData.MonsterIdToMonster;
            int lastLevel = gameData.Locations.Length - 1;
            int[] hardness = new int[monsters.Length];
            foreach (Monster monster in monsters)
            {
                hardness[monster.ID] = lastLevel < 0 || Acquisition(gameData, monster, lastLevel) == null ? Unobtainable : IsHardToAcquire(gameData, monster, lastLevel) ? 1 : 0;
            }
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach ((int result, int[] ingredients) in syntheses)
                {
                    long sum = GetIngredientHardness(ingredients, hardness);
                    if (sum < hardness[result])
                    {
                        hardness[result] = (int)sum;
                        changed = true;
                    }
                }
            }
            return hardness;
        }

        /// <summary>
        /// The hardness of the ingredients of a Synthesis, added up. long.MaxValue if one of them cannot be made at all.
        /// </summary>
        public static long GetIngredientHardness(int[] ingredients, int[] hardness) =>
            ingredients.Any(ingredient => hardness[ingredient] == Unobtainable) ? long.MaxValue : ingredients.Sum(ingredient => (long)hardness[ingredient]);

        /// <summary>
        /// The rule by which Syntheses are dropped, as a sentence: of the Syntheses that make a Monster, the ones stay whose ingredients are the least hard, added up.
        /// Returns the ones that stay, in their order.
        /// </summary>
        public static List<(int Result, int[] Ingredients)> KeepLeastHard(List<(int Result, int[] Ingredients)> syntheses, int[] hardness)
        {
            Dictionary<int, long> leastByResult = [];
            foreach ((int result, int[] ingredients) in syntheses)
            {
                long sum = GetIngredientHardness(ingredients, hardness);
                leastByResult[result] = leastByResult.TryGetValue(result, out long least) && least < sum ? least : sum;
            }
            return syntheses.Where(synthesis => GetIngredientHardness(synthesis.Ingredients, hardness) == leastByResult[synthesis.Result]).ToList();
        }

        /// <summary>
        /// Checks what SolverIndexBuilder.Build leaves of a game's Syntheses against the rule as it is put here: how hard every Monster is, and which Syntheses stay.
        /// Returns the Syntheses from before any were dropped.
        /// </summary>
        public static List<(int Result, int[] Ingredients)> AssertSynthesesDropped(GameData gameData, string description)
        {
            SolverIndex all = SolverIndexBuilder.Build(gameData, dropHardSyntheses: false);
            List<(int Result, int[] Ingredients)> before = GetSyntheses(all);
            int[] hardness = ComputeHardness(gameData, before);
            CollectionAssert.AreEqual(hardness, all.Hardness, description);
            // No Monster is harder to make with what is left.
            CollectionAssert.AreEqual(hardness, gameData.SolverIndex.Hardness, description);
            CollectionAssert.AreEqual(KeepLeastHard(before, hardness).Select(Describe).ToList(), GetSyntheses(gameData.SolverIndex).Select(Describe).ToList(), description);
            return before;
        }

        // Per list of Syntheses, for every Monster the positions of the Syntheses that it is an ingredient of. FromScratch is called for one list at every progress level.
        private static readonly ConditionalWeakTable<List<(int Result, int[] Ingredients)>, List<int>[]> s_usedIn = [];

        /// <summary>
        /// For every Monster, the best that can be done with an empty inventory at a progress level with a list of Syntheses, as (hard acquisitions, actions). Null for a Monster that cannot be had.
        /// "Best" is one of two things, and the two numbers are always kept apart and compared one after the other:
        /// - Hard acquisitions avoided at any price: the fewest hard acquisitions, and the fewest actions that a plan with that many takes.
        /// - shortestFirst: the fewest actions, as the Solver looks for them, and of the plans that are that short the one with the MOST hard acquisitions.
        ///   That is the worst that a Solver can do which only counts actions.
        /// </summary>
        public static (int Hard, int Actions)?[] FromScratch(GameData gameData, List<(int Result, int[] Ingredients)> syntheses, int progressLevel, bool shortestFirst = false)
        {
            Monster[] monsters = gameData.MonsterIdToMonster;
            int monsterCount = monsters.Length;
            (int Hard, int Actions)?[] best = new (int Hard, int Actions)?[monsterCount];
            bool[] finalized = new bool[monsterCount];
            List<int>[] usedIn = s_usedIn.GetValue(syntheses, list =>
            {
                List<int>[] lists = Enumerable.Range(0, monsterCount).Select(_ => new List<int>()).ToArray();
                for (int i = 0; i < list.Count; i++)
                {
                    foreach (int ingredient in list[i].Ingredients.Distinct())
                    {
                        lists[ingredient].Add(i);
                    }
                }
                return lists;
            });

            // True if a is the better of the two.
            bool Better((int Hard, int Actions) a, (int Hard, int Actions) b) => shortestFirst
                ? (a.Actions != b.Actions ? a.Actions < b.Actions : a.Hard > b.Hard)
                : (a.Hard != b.Hard ? a.Hard < b.Hard : a.Actions < b.Actions);

            foreach (Monster monster in monsters)
            {
                if (Acquisition(gameData, monster, progressLevel) != null)
                {
                    best[monster.ID] = (IsHardToAcquire(gameData, monster, progressLevel) ? 1 : 0, 1);
                }
            }
            // The best Monster that is not final yet can get no better: whatever it could still be made from is no better than it, and a Synthesis adds an action to that.
            while (true)
            {
                int next = -1;
                for (int monsterId = 0; monsterId < monsterCount; monsterId++)
                {
                    if (!finalized[monsterId] && best[monsterId] is (int, int) candidate && (next < 0 || Better(candidate, best[next]!.Value)))
                    {
                        next = monsterId;
                    }
                }
                if (next < 0)
                {
                    break;
                }
                finalized[next] = true;
                foreach (int i in usedIn[next])
                {
                    (int result, int[] ingredients) = syntheses[i];
                    if (finalized[result])
                    {
                        continue;
                    }
                    (int Hard, int Actions) total = (0, 1);
                    bool ready = true;
                    foreach (int ingredient in ingredients)
                    {
                        if (!finalized[ingredient])
                        {
                            ready = false;
                            break;
                        }
                        total = (total.Hard + best[ingredient]!.Value.Hard, total.Actions + best[ingredient]!.Value.Actions);
                    }
                    if (ready && (best[result] is not (int, int) known || Better(total, known)))
                    {
                        best[result] = total;
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// The number of hard acquisitions in a list of actions.
        /// </summary>
        public static int CountHardAcquisitions(GameData gameData, List<GameAction> actions) =>
            actions.Count(action => action is AcquireAction acquire && (acquire.AcquireType != AcquireType.Scout || gameData.MonsterIdToIsHardToScout[acquire.Monster.ID]));

        /// <summary>
        /// How many of each Monster a plan takes out of the inventory for good: what its Syntheses use of a Monster, less what the plan itself gets or makes of it.
        /// </summary>
        public static Dictionary<Monster, int> UsedUp(List<GameAction> actions, Monster target)
        {
            Dictionary<Monster, int> balance = new() { [target] = 1 };
            foreach (GameAction action in actions)
            {
                if (action is AcquireAction acquire)
                {
                    balance[acquire.Monster] = balance.GetValueOrDefault(acquire.Monster) - 1;
                }
                else if (action is SynthAction synth)
                {
                    balance[synth.Synthesis.Result] = balance.GetValueOrDefault(synth.Synthesis.Result) - 1;
                    foreach (Monster ingredient in synth.Synthesis.GetIngredients())
                    {
                        balance[ingredient] = balance.GetValueOrDefault(ingredient) + 1;
                    }
                }
            }
            return balance.Where(pair => pair.Value > 0).ToDictionary(pair => pair.Key, pair => pair.Value);
        }
    }
}
