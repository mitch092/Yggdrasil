using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Yggdrasil.Baker.Json;
using Yggdrasil.Baker.Rules;
using Yggdrasil.Games;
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
    [TestClass]
    public sealed partial class SolverTests
    {
        private static readonly Lazy<GameData> s_gameData = new(() => BakedGames.GetGameData(Game.Dqm3));
        private static readonly Lazy<GameData> s_dqm4 = new(() => BakedGames.GetGameData(Game.Dqm4));

        private static GameData RealGameData => s_gameData.Value;

        private static GameData GetData(Game game) => game == Game.Dqm3 ? s_gameData.Value : s_dqm4.Value;

        // The Syntheses of the two games from before the ones were dropped that take hard Monsters without needing to (SolverIndexBuilder.Build).
        private static readonly Lazy<List<(int Result, int[] Ingredients)>> s_allSyntheses = new(() => HardMonsters.GetSyntheses(SolverIndexBuilder.Build(s_gameData.Value, dropHardSyntheses: false)));
        private static readonly Lazy<List<(int Result, int[] Ingredients)>> s_allSynthesesDqm4 = new(() => HardMonsters.GetSyntheses(SolverIndexBuilder.Build(s_dqm4.Value, dropHardSyntheses: false)));

        private static List<(int Result, int[] Ingredients)> GetAllSyntheses(Game game) => game == Game.Dqm3 ? s_allSyntheses.Value : s_allSynthesesDqm4.Value;

        private static List<GameAction> SolveByName(GameData gameData, Dictionary<string, int> inventory, string target, int progressLevel) =>
            Solve(gameData, gameData.MonsterNameToMonster.InventoryFromNames(inventory), gameData.MonsterNameToMonster[target], progressLevel);

        private static bool CanAcquire(GameData gameData, Monster monster, AcquireType acquireType, int progressLevel) =>
            gameData.GetAcquireType(monster, progressLevel) == acquireType;

        /// <summary>
        /// Plays the actions one by one, and fails if any of them is not possible, or if the target is not in the inventory at the end.
        /// </summary>
        private static void AssertPlanWorks(GameData gameData, Dictionary<Monster, int> inventory, Monster target, int progressLevel, List<GameAction> actions)
        {
            Dictionary<Monster, int> current = new(inventory);
            foreach (GameAction action in actions)
            {
                if (action is AcquireAction acquire)
                {
                    Assert.IsTrue(CanAcquire(gameData, acquire.Monster, acquire.AcquireType, progressLevel), $"{acquire.Monster.Name} cannot be acquired by {acquire.AcquireType} at level {progressLevel}.");
                    current[acquire.Monster] = current.GetValueOrDefault(acquire.Monster) + 1;
                }
                else if (action is SynthAction synth)
                {
                    foreach ((Monster ingredient, int count) in synth.Synthesis.IngredientCounts())
                    {
                        Assert.IsGreaterThanOrEqualTo(count, current.GetValueOrDefault(ingredient), $"Not enough {ingredient.Name} to synthesize {synth.Synthesis.Result.Name}.");
                        current[ingredient] -= count;
                    }
                    current[synth.Synthesis.Result] = current.GetValueOrDefault(synth.Synthesis.Result) + 1;
                }
            }
            Assert.IsGreaterThan(0, current.GetValueOrDefault(target), $"{target.Name} is not in the inventory after the plan.");
        }

        /// <summary>
        /// An action in words, e.g. "Scout Slime" or "King Slime = Behemoth Slime + Behemoth Slime".
        /// </summary>
        private static string Describe(GameAction action) => action switch
        {
            AcquireAction acquire => $"{acquire.AcquireType} {acquire.Monster.Name}",
            SynthAction synth => $"{synth.Synthesis.Result.Name} = {string.Join(" + ", synth.Synthesis.GetIngredients().Select(monster => monster.Name))}",
            _ => "?",
        };

        /// <summary>
        /// Does an action: an acquisition adds its Monster to the inventory, and a Synthesis takes its ingredients and adds its result.
        /// </summary>
        private static void Apply(Dictionary<Monster, int> inventory, GameAction action)
        {
            if (action is AcquireAction acquire)
            {
                inventory[acquire.Monster] = inventory.GetValueOrDefault(acquire.Monster) + 1;
            }
            else if (action is SynthAction synth)
            {
                foreach ((Monster ingredient, int count) in synth.Synthesis.IngredientCounts())
                {
                    Assert.IsGreaterThanOrEqualTo(count, inventory.GetValueOrDefault(ingredient), $"Not enough {ingredient.Name} to synthesize {synth.Synthesis.Result.Name}.");
                    if (inventory[ingredient] == count)
                    {
                        inventory.Remove(ingredient);
                    }
                    else
                    {
                        inventory[ingredient] -= count;
                    }
                }
                inventory[synth.Synthesis.Result] = inventory.GetValueOrDefault(synth.Synthesis.Result) + 1;
            }
        }

        [TestMethod]
        [DataRow("Shell Slime", 3)]
        [DataRow("Behemoth Slime", 5)]
        [DataRow("Bubble Slime", 7)]
        [DataRow("King Slime", 11)]
        public void TestSolveFromScratch(string target, int expectedActions)
        {
            GameData gameData = RealGameData;
            List<GameAction> actions = SolveByName(gameData, [], target, 0);
            Assert.HasCount(expectedActions, actions);
            AssertPlanWorks(gameData, [], gameData.MonsterNameToMonster[target], 0, actions);
        }

        [TestMethod]
        public void TestSolveUsesInventory()
        {
            GameData gameData = RealGameData;
            // King Slime = Behemoth Slime + Behemoth Slime. A Behemoth Slime takes 5 actions to make from scratch.
            Assert.HasCount(1, SolveByName(gameData, new() { ["Behemoth Slime"] = 2 }, "King Slime", 0));
            // With only one Behemoth Slime, the other one still has to be made: 5 actions, plus the final synthesis.
            Dictionary<string, int> inventory = new() { ["Behemoth Slime"] = 1 };
            List<GameAction> actions = SolveByName(gameData, inventory, "King Slime", 0);
            Assert.HasCount(6, actions);
            AssertPlanWorks(gameData, gameData.MonsterNameToMonster.InventoryFromNames(inventory), gameData.MonsterNameToMonster["King Slime"], 0, actions);
        }

        [TestMethod]
        public void TestSolveReturnsEmptyWhenOwnedOrImpossible()
        {
            GameData gameData = RealGameData;
            Assert.IsEmpty(SolveByName(gameData, new() { ["King Slime"] = 1 }, "King Slime", 0));
            Assert.AreEqual(SolverIndexUtils.Unobtainable, gameData.SolverIndex.ScratchCosts[0][gameData.MonsterNameToMonster["Corvus"].ID]);
            Assert.IsEmpty(SolveByName(gameData, [], "Corvus", 0));
        }

        [TestMethod]
        public void TestSolveSynthesizesAsEarlyAsPossible()
        {
            GameData gameData = RealGameData;
            // From scratch, a synthesis can never come before its 2 ingredients, but it should come right after them.
            List<GameAction> actions = SolveByName(gameData, [], "King Slime", 0);
            Assert.IsInstanceOfType<AcquireAction>(actions[0]);
            Assert.IsInstanceOfType<AcquireAction>(actions[1]);
            Assert.IsInstanceOfType<SynthAction>(actions[2]);
            Assert.IsInstanceOfType<SynthAction>(actions[^1]);
            // Never more than 2 acquisitions in a row, as every synthesis in this plan has 2 ingredients.
            int run = 0;
            foreach (GameAction action in actions)
            {
                run = action is AcquireAction ? run + 1 : 0;
                Assert.IsLessThanOrEqualTo(2, run);
            }

            // When the inventory already holds the ingredients of a synthesis in the plan, that synthesis goes first.
            // King Slime = Behemoth Slime + Behemoth Slime, and King Bubble Slime needs a King Slime plus a Monster that has to be scouted.
            actions = SolveByName(gameData, new() { ["Behemoth Slime"] = 2 }, "King Bubble Slime", 0);
            Assert.HasCount(3, actions);
            Assert.IsInstanceOfType<SynthAction>(actions[0]);
            Assert.IsInstanceOfType<AcquireAction>(actions[1]);
            Assert.IsInstanceOfType<SynthAction>(actions[2]);
        }

        [TestMethod]
        public void TestSolveIsPure()
        {
            GameData gameData = RealGameData;
            Dictionary<Monster, int> inventory = gameData.MonsterNameToMonster.InventoryFromNames(new() { ["Behemoth Slime"] = 1, ["Slime"] = 3, ["Dracky"] = 2 });
            Dictionary<Monster, int> copy = new(inventory);
            Monster target = gameData.MonsterNameToMonster["King Slime"];
            List<GameAction> first = Solve(gameData, inventory, target, 5);
            List<GameAction> second = Solve(gameData, new Dictionary<Monster, int>(inventory.Reverse()), target, 5);
            CollectionAssert.AreEqual(first, second);
            CollectionAssert.AreEquivalent(copy, inventory);
        }

        /// <summary>
        /// A Monster that the player owns goes into the first step that wants one, however many more of it the plan needs later on.
        ///
        /// The plan for Corvus at the third location needs 18 Dragonthorns and 16 Cyclopes, and it begins with scouting one of each and synthesizing them into a Beleth.
        /// A player who has a Dragonthorn must not be told to scout one for that first Beleth, with their own being kept for some step far down the list.
        /// (The numbers are those of the game data, like the counts in Tests.cs.)
        /// </summary>
        [TestMethod]
        [DataRow(0, 0, 191, 18, 16, "Scout Dragonthorn | Scout Cyclops | Beleth = Dragonthorn + Cyclops")]
        [DataRow(1, 0, 190, 17, 16, "Scout Cyclops | Beleth = Dragonthorn + Cyclops")]
        [DataRow(0, 1, 190, 18, 15, "Scout Dragonthorn | Beleth = Dragonthorn + Cyclops")]
        [DataRow(1, 1, 189, 17, 15, "Beleth = Dragonthorn + Cyclops")]
        public void TestSolveUsesOwnedMonstersFirst(int dragonthorns, int cyclopes, int expectedActions, int expectedDragonthornScouts, int expectedCyclopsScouts, string expectedStart)
        {
            GameData gameData = RealGameData;
            const int ProgressLevel = 2;
            Monster corvus = gameData.MonsterNameToMonster["Corvus"];
            Dictionary<Monster, int> inventory = [];
            if (dragonthorns > 0)
            {
                inventory[gameData.MonsterNameToMonster["Dragonthorn"]] = dragonthorns;
            }
            if (cyclopes > 0)
            {
                inventory[gameData.MonsterNameToMonster["Cyclops"]] = cyclopes;
            }

            List<GameAction> actions = Solve(gameData, inventory, corvus, ProgressLevel);
            AssertPlanWorks(gameData, inventory, corvus, ProgressLevel, actions);
            Assert.HasCount(expectedActions, actions);
            Assert.AreEqual(expectedDragonthornScouts, actions.Count(action => Describe(action) == "Scout Dragonthorn"));
            Assert.AreEqual(expectedCyclopsScouts, actions.Count(action => Describe(action) == "Scout Cyclops"));
            int startLength = expectedStart.Split(" | ").Length;
            Assert.AreEqual(expectedStart, string.Join(" | ", actions.Take(startLength).Select(Describe)));
        }

        /// <summary>
        /// Follows a plan to its end. After every action the plan is solved again for the inventory as it is then, and that must give what was left of the plan, in the same order.
        /// Also solves with the length of the answer given (which is how the web app asks after a step is ticked off): that must make no difference to the answer.
        /// Returns the number of actions.
        /// </summary>
        private static int AssertSolveAgreesWithItself(GameData gameData, Dictionary<Monster, int> inventory, Monster target, int progressLevel)
        {
            Dictionary<Monster, int> current = new(inventory);
            Solution first = SolveWithLimit(gameData, current, target, progressLevel, long.MaxValue);
            Assert.IsTrue(first.IsShortest);
            List<GameAction> plan = first.Actions;
            int length = plan.Count;
            for (int done = 1; done <= length; done++)
            {
                string description = $"{target.Name} at level {progressLevel}, after {done} of {length} actions ({Describe(plan[0])})";
                Apply(current, plan[0]);
                List<GameAction> rest = plan.GetRange(1, plan.Count - 1);

                Solution again = SolveWithLimit(gameData, current, target, progressLevel, long.MaxValue);
                Assert.IsTrue(again.IsShortest, description);
                CollectionAssert.AreEqual(rest.Select(Describe).ToList(), again.Actions.Select(Describe).ToList(), description);

                Solution known = SolveWithLimit(gameData, current, target, progressLevel, long.MaxValue, rest.Count);
                Assert.IsTrue(known.IsShortest, description);
                CollectionAssert.AreEqual(again.Actions, known.Actions, description);
                plan = again.Actions;
            }
            Assert.IsGreaterThan(0, current.GetValueOrDefault(target));
            return length;
        }

        /// <summary>
        /// The Solver agrees with itself: when the player does the first action of a plan and the plan is solved again, the answer is the rest of that plan.
        /// The web app relies on this. It solves again after every step that the player ticks off, and the steps that are left should not be rearranged by that.
        ///
        /// This holds for every plan that is the from-scratch plan with the player's own Monsters taken out of it (see SolverUtils.SolveWithLimit), so for every plan that starts
        /// from an inventory that cannot shorten it. Here: random targets with nothing owned, in both games, and the plan that this was first seen to go wrong for.
        /// With an inventory that offers other ways to the target, the Solver can settle on another plan of the same length after a step. That is not tested for here.
        ///
        /// Some of the plans have hard acquisitions in them: a Monster that was hard to get is, one solve later, a Monster in the inventory like any other.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, 31)]
        [DataRow(Game.Dqm4, 32)]
        public void TestSolveAgreesWithItself(Game game, int seed)
        {
            GameData gameData = GetData(game);
            Monster[] monsters = gameData.MonsterIdToMonster;
            Random random = new(seed);
            int plans = 0;
            int hardPlans = 0;
            for (int round = 0; round < 1000 && plans < 30; round++)
            {
                int progressLevel = random.Next(gameData.Locations.Length);
                Monster target = monsters[random.Next(monsters.Length)];
                // Plans of a few actions test little, and long ones are left out to keep the test short: every action is two more calls of the Solver.
                int scratchCost = gameData.SolverIndex.ScratchCosts[progressLevel][target.ID];
                if (scratchCost is < 6 or > 100)
                {
                    continue;
                }
                plans++;
                hardPlans += HardMonsters.CountHardAcquisitions(gameData, Solve(gameData, [], target, progressLevel)) > 0 ? 1 : 0;
                Assert.AreEqual(scratchCost, AssertSolveAgreesWithItself(gameData, [], target, progressLevel));
            }
            Assert.AreEqual(30, plans);
            Assert.IsGreaterThan(0, hardPlans);

            if (game == Game.Dqm3)
            {
                // Its inventories along the way hold up to four Dragonthorns and Cyclopes at once, next to what was synthesized from the others.
                Assert.AreEqual(191, AssertSolveAgreesWithItself(gameData, [], gameData.MonsterNameToMonster["Corvus"], 2));
                // A plan that starts with Monsters of the from-scratch plan in the inventory is such a plan too.
                Dictionary<Monster, int> inventory = gameData.MonsterNameToMonster.InventoryFromNames(new() { ["Dragonthorn"] = 3, ["Cyclops"] = 1, ["Slime"] = 2 });
                AssertSolveAgreesWithItself(gameData, inventory, gameData.MonsterNameToMonster["Corvus"], 2);
                // Two Metal King Slimes to scout, of which the player has one already.
                AssertSolveAgreesWithItself(gameData, gameData.MonsterNameToMonster.InventoryFromNames(new() { ["Metal King Slime"] = 1 }), gameData.MonsterNameToMonster["Grandpa Slime"], 34);
            }
        }

        /// <summary>
        /// What the web app does with a plan, here for inventories that open up other ways to the target: after every action the plan is solved again with its length given,
        /// and that has to come up with a plan of that length. It need not be what was left of the plan before (see TestSolveAgreesWithItself), so that is not checked.
        ///
        /// Every answer has to come within the search limit of the web app's second stage. The web app itself sets no limit when it knows the length, and waits:
        /// an inventory for which the Solver does not find the plan that it was one action away from a moment ago would leave the player waiting for good.
        /// Random inventories did not turn up such inputs, and following plans did (the last two of TestSolveProvesLongPlans).
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, 41)]
        [DataRow(Game.Dqm4, 42)]
        public void TestSolveFollowsPlans(Game game, int seed)
        {
            const long SearchLimit = 30_000_000;
            GameData gameData = GetData(game);
            Monster[] monsters = gameData.MonsterIdToMonster;
            Random random = new(seed);
            int plans = 0;
            int actions = 0;
            int shortened = 0;
            for (int round = 0; round < 1000 && plans < 30; round++)
            {
                int progressLevel = random.Next(gameData.Locations.Length);
                Dictionary<Monster, int> inventory = [];
                int size = random.Next(1, 26);
                for (int i = 0; i < size; i++)
                {
                    inventory[monsters[random.Next(monsters.Length)]] = random.Next(1, 5);
                }
                Monster target = monsters[random.Next(monsters.Length)];
                if (inventory.ContainsKey(target))
                {
                    continue;
                }
                Solution first = SolveWithLimit(gameData, inventory, target, progressLevel, SearchLimit);
                // Plans of a few actions test little, and long ones are left out to keep the test short.
                if (!first.IsShortest || first.Actions.Count is < 4 or > 120)
                {
                    continue;
                }
                plans++;
                int scratchCost = gameData.SolverIndex.ScratchCosts[progressLevel][target.ID];
                shortened += first.Actions.Count < scratchCost ? 1 : 0;
                Dictionary<Monster, int> current = new(inventory);
                List<GameAction> plan = first.Actions;
                while (plan.Count > 0)
                {
                    string description = $"{target.Name} at level {progressLevel}, {plan.Count} actions left, before {Describe(plan[0])}";
                    Apply(current, plan[0]);
                    Solution known = SolveWithLimit(gameData, current, target, progressLevel, SearchLimit, plan.Count - 1);
                    Assert.IsTrue(known.IsShortest, description);
                    Assert.HasCount(plan.Count - 1, known.Actions, description);
                    plan = known.Actions;
                    actions++;
                }
                Assert.IsGreaterThan(0, current.GetValueOrDefault(target));
            }
            Assert.AreEqual(30, plans);
            // Guards against plans that the inventory has no part in: those are the from-scratch plans of TestSolveAgreesWithItself.
            Assert.IsGreaterThan(10, shortened);
            Assert.IsGreaterThan(300, actions);
        }

        /// <summary>
        /// A caller that knows how long the shortest plan is gets the same plan as one that does not, whatever the search limit: knowing the length only ends the search sooner.
        /// A length that is too short, or that no plan can have, changes nothing at all.
        /// </summary>
        [TestMethod]
        public void TestSolveWithKnownLength()
        {
            GameData gameData = RealGameData;
            Random random = new(5151);
            Monster[] monsters = gameData.MonsterIdToMonster;
            for (int round = 0; round < 80; round++)
            {
                int progressLevel = random.Next(35);
                Dictionary<Monster, int> inventory = [];
                int size = random.Next(0, 14);
                for (int i = 0; i < size; i++)
                {
                    inventory[monsters[random.Next(monsters.Length)]] = random.Next(1, 3);
                }
                Monster target = monsters[random.Next(monsters.Length)];
                if (inventory.ContainsKey(target))
                {
                    continue;
                }
                string description = $"round {round}, target {target.Name}, level {progressLevel}";
                Solution exact = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue);
                Assert.IsTrue(exact.IsShortest, description);
                int length = exact.Actions.Count;

                foreach (long searchLimit in new long[] { 0, 1000, 100_000, long.MaxValue })
                {
                    Solution plain = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimit);
                    Solution known = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimit, length);
                    CollectionAssert.AreEqual(plain.Actions, known.Actions, $"{description}, limit {searchLimit}");
                    // With the length known, a plan of that length needs no proof.
                    Assert.AreEqual(plain.IsShortest || plain.Actions.Count == length, known.IsShortest, $"{description}, limit {searchLimit}");
                }
                foreach (int wrongLength in new[] { length - 1, UnknownLength, -7, int.MaxValue })
                {
                    if (wrongLength == 0 && length == 0)
                    {
                        continue;
                    }
                    Solution other = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue, wrongLength);
                    Assert.IsTrue(other.IsShortest, $"{description}, known length {wrongLength}");
                    CollectionAssert.AreEqual(exact.Actions, other.Actions, $"{description}, known length {wrongLength}");
                }
            }
        }

        /// <summary>
        /// With an empty inventory, every obtainable Monster must take exactly its precomputed from-scratch cost, and the plan must work.
        /// And the plan must be the one that avoids hard acquisitions at any price: it has the fewest that any plan can have, and of the plans with that many it is the shortest.
        /// What that takes is worked out here on the Syntheses from before any were dropped for taking hard Monsters (HardMonsters.FromScratch).
        /// The Solver only looks for the shortest plan: that this is also the one with the fewest hard acquisitions is what dropping those Syntheses is for.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, new[] { 0, 9, 20, 34 })]
        [DataRow(Game.Dqm4, new[] { 0, 1, 19, 37 })]
        public void TestSolveEveryMonsterFromScratch(Game game, int[] progressLevels)
        {
            GameData gameData = GetData(game);
            List<(int Result, int[] Ingredients)> allSyntheses = GetAllSyntheses(game);
            foreach (int progressLevel in progressLevels)
            {
                int[] scratchCosts = gameData.SolverIndex.ScratchCosts[progressLevel];
                (int Hard, int Actions)?[] expected = HardMonsters.FromScratch(gameData, allSyntheses, progressLevel);
                foreach (Monster target in gameData.MonsterIdToMonster)
                {
                    string description = $"{target.Name} at level {progressLevel}";
                    Solution solution = SolveWithLimit(gameData, [], target, progressLevel, long.MaxValue);
                    Assert.IsTrue(solution.IsShortest, description);
                    if (expected[target.ID] is not (int hard, int count))
                    {
                        Assert.IsEmpty(solution.Actions, description);
                        Assert.AreEqual(Unobtainable, scratchCosts[target.ID], description);
                        continue;
                    }
                    Assert.HasCount(count, solution.Actions, description);
                    Assert.AreEqual(count, scratchCosts[target.ID], description);
                    Assert.AreEqual(hard, HardMonsters.CountHardAcquisitions(gameData, solution.Actions), description);
                    AssertPlanWorks(gameData, [], target, progressLevel, solution.Actions);
                }
            }
        }

        /// <summary>
        /// What the player asked for, in their words: "I don't want to see any plans contain hard monsters if they weren't required."
        /// With everything unlocked and nothing owned, a plan has exactly as many hard acquisitions as its target is hard, which is none for a target that can be made without any.
        /// And a plan for such a target has no hard Monster anywhere in it.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3)]
        [DataRow(Game.Dqm4)]
        public void TestSolveAvoidsHardMonsters(Game game)
        {
            GameData gameData = GetData(game);
            int[] hardness = gameData.SolverIndex.Hardness;
            int lastLevel = gameData.Locations.Length - 1;
            foreach (Monster target in gameData.MonsterIdToMonster)
            {
                List<GameAction> actions = Solve(gameData, [], target, lastLevel);
                Assert.IsNotEmpty(actions, target.Name);
                Assert.AreEqual(hardness[target.ID], HardMonsters.CountHardAcquisitions(gameData, actions), target.Name);
                if (hardness[target.ID] > 0)
                {
                    continue;
                }
                foreach (GameAction action in actions)
                {
                    IEnumerable<Monster> involved = action is SynthAction synth ? synth.Synthesis.GetIngredients().Append(synth.Synthesis.Result) : [((AcquireAction)action).Monster];
                    foreach (Monster monster in involved)
                    {
                        Assert.AreEqual(0, hardness[monster.ID], $"{monster.Name} in the plan for {target.Name}");
                    }
                }
            }
        }

        /// <summary>
        /// Hard Monsters that the player owns. A plan uses one where the Monster that it goes into cannot be made without, and for nothing else:
        /// not to fill a place that any Monster of a family can fill, and not to save itself a few actions.
        /// </summary>
        [TestMethod]
        public void TestSolveWithOwnedHardMonsters()
        {
            GameData gameData = RealGameData;
            const int LastLevel = 34;
            Dictionary<string, Monster> byName = gameData.MonsterNameToMonster;
            Monster metalSlime = byName["Metal Slime"];
            Monster liquidMetalSlime = byName["Liquid Metal Slime"];
            Monster metalKingSlime = byName["Metal King Slime"];
            Monster gemSlime = byName["Gem slime"];
            int[] hardness = gameData.SolverIndex.Hardness;

            List<GameAction> Plan(Monster target, int progressLevel, params (Monster Monster, int Count)[] owned)
            {
                Dictionary<Monster, int> inventory = owned.ToDictionary(entry => entry.Monster, entry => entry.Count);
                Solution solution = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue);
                Assert.IsTrue(solution.IsShortest);
                AssertPlanWorks(gameData, inventory, target, progressLevel, solution.Actions);
                return solution.Actions;
            }

            // A Gem slime takes a Metal King Slime. Out of nothing that one is scouted, and the player's own is used if there is one.
            List<GameAction> gemPlan = Plan(gemSlime, LastLevel);
            Assert.HasCount(11, gemPlan);
            Assert.AreEqual("Scout Metal King Slime", gemPlan.Where(action => action is AcquireAction acquire && hardness[acquire.Monster.ID] > 0).Select(Describe).Single());
            List<GameAction> gemPlanWithOne = Plan(gemSlime, LastLevel, (metalKingSlime, 1));
            Assert.HasCount(10, gemPlanWithOne);
            Assert.AreEqual(0, HardMonsters.CountHardAcquisitions(gameData, gemPlanWithOne));
            Assert.AreEqual(1, HardMonsters.UsedUp(gemPlanWithOne, gemSlime)[metalKingSlime]);

            // A Grandpa Slime takes two. One owned Metal King Slime leaves one to scout.
            Monster grandpaSlime = byName["Grandpa Slime"];
            Assert.AreEqual(2, HardMonsters.CountHardAcquisitions(gameData, Plan(grandpaSlime, LastLevel)));
            Assert.AreEqual(1, HardMonsters.CountHardAcquisitions(gameData, Plan(grandpaSlime, LastLevel, (metalKingSlime, 1))));
            Assert.AreEqual(0, HardMonsters.CountHardAcquisitions(gameData, Plan(grandpaSlime, LastLevel, (metalKingSlime, 2))));

            // A Metal King Slime can be scouted, or made out of two Liquid Metal Slimes: every way to it takes a metal slime, so none of them is dropped.
            // Out of nothing, scouting it is one action and the plan. With two Liquid Metal Slimes in the inventory the Synthesis is one action as well:
            // which of the two the plan then is, is the Solver's choice between equals (SolverUtils.SolveWithLimit), and nothing here says that it avoids the scouting.
            Assert.AreEqual("Scout Metal King Slime", string.Join(" | ", Plan(metalKingSlime, LastLevel).Select(Describe)));
            Assert.HasCount(1, Plan(metalKingSlime, LastLevel, (liquidMetalSlime, 2)));
            Assert.HasCount(1, Plan(metalKingSlime, LastLevel, (metalSlime, 4)));
            // Where Metal King Slimes cannot be scouted yet, the player's own metal slimes are what the plan is made of: four Metal Slimes to scout become two, or none.
            Assert.AreEqual(4, HardMonsters.CountHardAcquisitions(gameData, Plan(metalKingSlime, 15)));
            Assert.AreEqual(2, HardMonsters.CountHardAcquisitions(gameData, Plan(metalKingSlime, 15, (liquidMetalSlime, 1))));
            Assert.AreEqual("Metal King Slime = Liquid Metal Slime + Liquid Metal Slime", string.Join(" | ", Plan(metalKingSlime, 15, (liquidMetalSlime, 2)).Select(Describe)));

            // The other way round: hard Monsters in the inventory change nothing about a plan that has no need for them.
            // A Metal King Slime fits wherever a recipe takes any Monster of the Slime family, and so did the plans, before those Syntheses were dropped.
            Dictionary<Monster, int> hardInventory = new() { [metalSlime] = 2, [liquidMetalSlime] = 2, [metalKingSlime] = 2, [gemSlime] = 1 };
            int easyTargets = 0;
            foreach (Monster target in gameData.MonsterIdToMonster)
            {
                if (hardness[target.ID] > 0)
                {
                    continue;
                }
                easyTargets++;
                CollectionAssert.AreEqual(Solve(gameData, [], target, LastLevel), Solve(gameData, hardInventory, target, LastLevel), target.Name);
            }
            Assert.AreEqual(461, easyTargets);
        }

        /// <summary>
        /// Random inventories on the real game: every plan must work and be proven to be the shortest, and owning Monsters must never make a plan longer.
        /// The rows differ in how many different Monsters an inventory holds at most, and how many of each. The large inventories are the hard ones for the Solver:
        /// they hold dozens of different Monsters that a plan wants more of than the player owns, and some of their targets cannot be made at all although every ingredient seems to be within reach.
        ///
        /// The expected numbers are the number of queries, the total length of all plans, and the number of hard acquisitions in them. They are regression values, from when the Solver's two exact searches
        /// were checked against each other on these inventories. A total only changes if some plan changes, so like the counts in Tests.cs it has to be derived again when the game data changes, and only then.
        /// </summary>
        [TestMethod]
        [DataRow(12345, 25, 4, 2350, 12891, 212)]
        [DataRow(2, 25, 4, 2336, 14319, 304)]
        [DataRow(1, 60, 6, 2275, 10195, 272)]
        [DataRow(9, 150, 2, 2073, 7704, 145)]
        public void TestSolveRandomInventories(int seed, int maxOwnedTypes, int maxOwnedCount, int expectedQueries, int expectedActions, int expectedHardAcquisitions)
        {
            GameData gameData = RealGameData;
            Random random = new(seed);
            Monster[] monsters = gameData.MonsterIdToMonster;
            int solved = 0;
            int totalActions = 0;
            int totalHardAcquisitions = 0;
            for (int round = 0; round < 300; round++)
            {
                int progressLevel = random.Next(35);
                Dictionary<Monster, int> inventory = [];
                int size = random.Next(1, maxOwnedTypes);
                for (int i = 0; i < size; i++)
                {
                    inventory[monsters[random.Next(monsters.Length)]] = random.Next(1, maxOwnedCount);
                }
                for (int i = 0; i < 8; i++)
                {
                    Monster target = monsters[random.Next(monsters.Length)];
                    if (inventory.ContainsKey(target))
                    {
                        continue;
                    }
                    Solution solution = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue);
                    Assert.IsTrue(solution.IsShortest, $"round {round}, target {target.Name}, level {progressLevel}");
                    List<GameAction> actions = solution.Actions;
                    int scratchCost = gameData.SolverIndex.ScratchCosts[progressLevel][target.ID];
                    solved++;
                    totalActions += actions.Count;
                    totalHardAcquisitions += HardMonsters.CountHardAcquisitions(gameData, actions);
                    if (actions.Count > 0)
                    {
                        AssertPlanWorks(gameData, inventory, target, progressLevel, actions);
                        Assert.IsLessThanOrEqualTo(scratchCost, actions.Count);
                    }
                    else
                    {
                        Assert.AreEqual(Unobtainable, scratchCost);
                    }
                }
            }
            Assert.AreEqual(expectedQueries, solved);
            Assert.AreEqual(expectedActions, totalActions);
            Assert.AreEqual(expectedHardAcquisitions, totalHardAcquisitions);
        }

        /// <summary>
        /// The search limit only decides how hard the search tries: with any limit the plan works, a plan that is reported as the shortest is as short as the one found without a limit,
        /// and no plan is shorter than that one.
        /// </summary>
        [TestMethod]
        public void TestSolveWithLimit()
        {
            GameData gameData = RealGameData;
            Random random = new(4242);
            Monster[] monsters = gameData.MonsterIdToMonster;
            int unproven = 0;
            for (int round = 0; round < 60; round++)
            {
                int progressLevel = random.Next(35);
                Dictionary<Monster, int> inventory = [];
                int size = random.Next(1, 12);
                for (int i = 0; i < size; i++)
                {
                    inventory[monsters[random.Next(monsters.Length)]] = random.Next(1, 3);
                }
                Monster target = monsters[random.Next(monsters.Length)];
                if (inventory.ContainsKey(target))
                {
                    continue;
                }
                Solution exact = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue);
                Assert.IsTrue(exact.IsShortest);
                foreach (long searchLimit in new long[] { 0, 1000, 100_000 })
                {
                    Solution limited = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimit);
                    if (limited.Actions.Count > 0)
                    {
                        AssertPlanWorks(gameData, inventory, target, progressLevel, limited.Actions);
                        Assert.IsGreaterThanOrEqualTo(exact.Actions.Count, limited.Actions.Count);
                    }
                    if (limited.IsShortest)
                    {
                        Assert.HasCount(exact.Actions.Count, limited.Actions);
                    }
                    unproven += limited.IsShortest ? 0 : 1;
                }
            }
            // Guards against the limit never being reached, which would make this test pointless.
            Assert.IsGreaterThan(0, unproven);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => SolveWithLimit(gameData, [], monsters[0], 0, -1));
        }

        /// <summary>
        /// Inputs of the second game that the count search (SolverUtils.ReducedSearch.CountSearch) has to get right for the Solver to answer at all, each a late Monster at an early location,
        /// whose plan is hundreds of Syntheses that the inventory can shorten in a great many ways.
        ///
        /// The first three are plans that the Solver could not prove to be the shortest in 200 million search steps, which is seconds, and now proves in a few million.
        /// What that took: going back to the top of the search whenever a better plan is found, and cuts there.
        ///
        /// The last two are from following a plan (TestSolveFollowsPlans): inventories that are one action further along a plan that the Solver had found, so that a plan of this length
        /// was certain to exist, and the count search did not find it in 400 million steps. What that took: runs. A search that has come to its share of dead ends starts over
        /// and decides differently, instead of going on from a first decision that was wrong.
        ///
        /// The limit is the one of the web app's second stage (PlannerEngine), so this is also a check that the site answers these with a proven plan in about a second.
        /// A limit counts search steps and not time, so the test does not depend on the machine it runs on.
        /// </summary>
        [TestMethod]
        [DataRow("Damniuni", 1, 139, "Bubble Slime x3; Slime Knight x3; Onion Slime x3; Sugarstar Slime x3; Mottle King Slime x1; Emperor Slime x4; Killer Gila x3; Noble Gasbagon x2; Crowgre x1; Chimaera x4; Beanie Meanie x3; Snowbird x3; Metal Scorpion x2; Orc x3; Vampire Cat x1; Red Mist x2; Killing Machine x3; Slaughtomaton x3; The Time Being x1; Hellbound Horror x1; Tyriant x3; Thespidor x3; Thespidor Revival x1; Dhoulmagus x1")]
        [DataRow("Xenlon", 1, 471, "Bubble Slime x5; Mottle She-Slime x1; Alabast Dragon x5; Greygnarl x2; Smashin' Crab x6; Octopot x3; Palooka Prawn x4; Rotten Cotton x6; Notso Macho x1; Mohawker x4; String Fella x4; Hulagan x3; Minidemon x1; Hypothermion x5; Wrecktor x1; Pruslas x1; Pazuzu x6; Rottenweiler x6; Dullahan x6; Baramos x5")]
        [DataRow("Zoma", 9, 772, "Bad Egg x1; Healslime x2; Sugarstar Slime x2; Scuttle Slime x1; Jester Slime x2; Indignus x2; Stark Raven x1; Octopot x2; Hades Condor x2; Platypunk x2; Napir x1; Ewwnicorn x2; Eyevory Tusk-Tusk x1; Purrgatroyd x2; Ticking Timeburrm x2; Freezing Fog x1; Bag o' Tricks x1; Dancing Flame x2; Penny Pincher x1; Mimic x1; Crystal Harmonyx x1; Winky x2; Gremlin x1; Hangelabra x1; Gryphon x2; Muddy Hand x1; Hellbound Hair-Raiser x2; Damniuni x2; Dhoulmagus x2; Eggsoskeleton-Man x1; Smirking Serpent x2")]
        [DataRow("Nokturnus", 16, 288, "Mechan-o'-Wyrm x6; Will-o'-the-Whips x3; She-Slime x1; Exterminape x3; Overkilling Machine x3; Gangleclaw x1; Bad Apple x6; Skipper x1; Jasper Unbound x3; Krystalinda x3; Dracky x5; Gryphon x3; Pteranodon x3; Hangelabra x3; Thaumatosaurus x2; Prestidigitator x2; Stabosaur x4; Raptile x3; Tuffpoise x4; Silvapithecus x1; Stainless Scrapper x4; Firebird x4; Bomboulder x6; Sculptrice x2; Monolog x6; Fandangow x5; Infanticore x1")]
        [DataRow("Calasmos", 11, 137, "Grim Rider x1; Cyber Slime x1; Razerburn x1; Slime Stack x2; Chimaera x1; Elysian Dragling x2; Rantingen Raven x1; Dancing Flame x1; Pruslas x1; Restless Armour x2; Mortamor x2; Armoured Scorpion x1; Rebjørn x1; Rhapthorne x2; Old Man of the Sea x2; Odd Cob x2; Delusionist x1; Mottle She-Slime x1; Great Sabrecub x1; Bludgerigar x1; Tentacular x1; Eggsoskeleton-Man x1; Bodkin Archer x1; Orochi x1; Marislime x1; Dark King Slime x1; Woebergine x1; The Dragonlord x2; Dragon Slime x1; Clobster x1; Wax Murderer x1; Don Mole x1; Professaurus x1; Diamond Slime x2; Drackyma x1; Stainless Scrapper x1; Bilhaw x1; Jowler x1; Gremlin x2; Freezing Fog x1; Teeny Sanguini x2; Winky x1; Coconut Slime x2; Drohl Drone x1; Cumulus Rex x2; Gem Slime x2; Great Dragon x1; Wight King x2; Soft Serve Spook x2; Bad Apple x1; Scarfish x1; Bjørn x1; Guaardvark x2; Wing Slime x2; Slionheart x1; Grincinerator x2; Überkilling Machine x2; Shadow x2; Splatypunk x1; Scruffy x1; Wyrtle x2; Dwight x1; Greater Platypink x1; Damniuni x2; Liege Lizard x1; Fuzzy x1; Mechan-o'-Wyrm x1; Pocus Poppet x1; Orgodemir x2; Grandpa Slime x2; Thespidor Revival x1; Blamara x2; Aamon x2; Green Dragon x2; Liquid Metal Slime x1; Hellion x1; Mottle Slime x2; Vegandragora x2; Robo'sun x1; Treeface x2; Fouler Jowler x1; Atlas x2; Warhog x1; Fandangow x1; Ramia x2; She-Slime x1; Peeper x1; Hammerhood x1; Healslime x1; Corpse Gladiator x1; Snail Slime x1; Marquis de Léon x2; Komodo x1; Soda Fiend x2; Greygnarl x2; Dark Slime x1; Ewwnicorn x1; Platypunk x1; Firn Fiend x1; Will-o'-the-Whips x2; Overkilling Machine x1; Killing Machine x1")]
        public void TestSolveProvesLongPlans(string targetName, int progressLevel, int expectedLength, string owned)
        {
            GameData gameData = GetData(Game.Dqm4);
            Monster target = gameData.MonsterNameToMonster[targetName];
            Dictionary<Monster, int> inventory = [];
            foreach (string entry in owned.Split("; "))
            {
                int at = entry.LastIndexOf(" x", StringComparison.Ordinal);
                inventory[gameData.MonsterNameToMonster[entry[..at]]] = int.Parse(entry[(at + 2)..], CultureInfo.InvariantCulture);
            }

            Solution solution = SolveWithLimit(gameData, inventory, target, progressLevel, 30_000_000);
            Assert.IsTrue(solution.IsShortest);
            Assert.HasCount(expectedLength, solution.Actions);
            AssertPlanWorks(gameData, inventory, target, progressLevel, solution.Actions);
        }

        /// <summary>
        /// Solves with both of the Solver's exact searches together, which is what Solve does, and with each of them on its own (see SolverUtils.ExactSearch):
        /// the label search with its labels stored both ways, and the count search without cuts to speak of and with every cut that it can make.
        /// With every cut, the count search also starts over at every dead end, which it otherwise does so rarely that these games would not see it happen.
        /// The last way is a count search that is left with the work and then breaks down, so that the label search has to take over from wherever that was.
        /// Every one of them must prove its plan to be the shortest, so all plans must be equally long, and all must work. Returns the plan that Solve gives.
        /// </summary>
        private static List<GameAction> SolveEveryWay(GameData gameData, Dictionary<Monster, int> inventory, Monster target, int progressLevel, string description)
        {
            Solution solution = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue);
            Assert.IsTrue(solution.IsShortest, description);
            CollectionAssert.AreEqual(solution.Actions, Solve(gameData, inventory, target, progressLevel), description);
            foreach (ExactSearch exactSearch in new[] { ExactSearch.Both, ExactSearch.Labels, ExactSearch.WideLabels, ExactSearch.Counts, ExactSearch.Cuts, ExactSearch.BrokenCounts })
            {
                Solution other = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue, exactSearch);
                Assert.IsTrue(other.IsShortest, $"{description}, {exactSearch}");
                Assert.HasCount(solution.Actions.Count, other.Actions, $"{description}, {exactSearch}");
                if (other.Actions.Count > 0)
                {
                    AssertPlanWorks(gameData, inventory, target, progressLevel, other.Actions);
                }
                // Knowing the length of the answer must not change it (see SolveWithLimit).
                Solution known = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue, solution.Actions.Count, exactSearch);
                Assert.IsTrue(known.IsShortest, $"{description}, {exactSearch}, known length");
                CollectionAssert.AreEqual(other.Actions, known.Actions, $"{description}, {exactSearch}, known length");
            }
            return solution.Actions;
        }

        /// <summary>
        /// The exactness test. Generates small random games, and compares the Solver (see SolveEveryWay) against a breadth first search over every possible sequence of actions.
        /// The games are small enough for that search to be feasible, but have everything the real game has:
        /// specific and family based recipes, 4 ingredient recipes, Monsters that unlock later, Monsters that are hard to get, and inventories too small for what the cheapest plan wants.
        ///
        /// The Syntheses of that search are the ones that are left after those that take hard Monsters without needing to are dropped, and every game is also the check on that step:
        /// what is left has to be what the rule says, with the rule and the hardness of the Monsters worked out here (HardMonsters.AssertSynthesesDropped).
        ///
        /// In the games of the second row most 2 ingredient recipes take two of one Monster (see TestSolveMatchesExhaustivePlans for what that is about).
        /// </summary>
        [TestMethod]
        [DataRow(2026, 0)]
        [DataRow(2027, 60)]
        public void TestSolveMatchesBruteForce(int seed, int pairChance)
        {
            const int MaxDepth = 7;
            Random random = new(seed);
            int compared = 0;
            int nonTrivial = 0;
            int hardPlans = 0;
            int prunedGames = 0;
            int longerPlans = 0;
            int lostPlans = 0;
            for (int game = 0; game < 600; game++)
            {
                GameData gameData = CreateRandomGame(random, pairChance: pairChance);
                Monster[] monsters = gameData.MonsterIdToMonster;
                List<(int Result, int[] Ingredients)> allSyntheses = HardMonsters.AssertSynthesesDropped(gameData, $"game {game}");
                List<(int Result, int[] Ingredients)> syntheses = HardMonsters.GetSyntheses(gameData.SolverIndex);
                prunedGames += syntheses.Count < allSyntheses.Count ? 1 : 0;
                for (int query = 0; query < 6; query++)
                {
                    int progressLevel = random.Next(2);
                    Dictionary<Monster, int> inventory = [];
                    int size = random.Next(0, 5);
                    for (int i = 0; i < size; i++)
                    {
                        inventory[monsters[random.Next(monsters.Length)]] = random.Next(1, 3);
                    }
                    Monster target = monsters[random.Next(monsters.Length)];
                    if (inventory.ContainsKey(target))
                    {
                        continue;
                    }

                    string description = $"game {game}, query {query}, target {target.Name}, level {progressLevel}, inventory [{string.Join(", ", inventory.Select(pair => $"{pair.Key.Name} x{pair.Value}"))}]";
                    List<GameAction> actions = SolveEveryWay(gameData, inventory, target, progressLevel, description);
                    int expected = BruteForce(gameData, syntheses, inventory, target, progressLevel, MaxDepth);
                    if (expected < 0)
                    {
                        Assert.IsTrue(actions.Count == 0 || actions.Count > MaxDepth, description);
                    }
                    else
                    {
                        Assert.HasCount(expected, actions, description);
                        compared++;
                        nonTrivial += expected > 1 && inventory.Count > 0 ? 1 : 0;
                        hardPlans += HardMonsters.CountHardAcquisitions(gameData, actions) > 0 ? 1 : 0;
                    }
                    if (actions.Count > 0)
                    {
                        AssertPlanWorks(gameData, inventory, target, progressLevel, actions);
                    }
                    // What the dropped Syntheses were good for: a shorter plan, or in a made up game like these a plan at all, where the other way to the Monster only opens up later.
                    int withAll = syntheses.Count < allSyntheses.Count ? BruteForce(gameData, allSyntheses, inventory, target, progressLevel, MaxDepth) : expected;
                    Assert.IsTrue(expected < 0 || (withAll >= 0 && withAll <= expected), description);
                    longerPlans += withAll >= 0 && expected > withAll ? 1 : 0;
                    lostPlans += withAll >= 0 && actions.Count == 0 ? 1 : 0;
                }
            }
            // Guards against the generator degenerating into trivial cases.
            Assert.IsGreaterThan(1000, compared);
            Assert.IsGreaterThan(300, nonTrivial);
            Assert.IsGreaterThan(500, hardPlans);
            Assert.IsGreaterThan(300, prunedGames);
            Assert.IsGreaterThan(40, longerPlans);
            // The rule does not promise that every Monster can still be made at every progress level, only the data of the real games does (TestHardSynthesesAreNotNeeded). These games show it.
            Assert.IsGreaterThan(0, lostPlans);
        }

        /// <summary>
        /// A second exactness test (again of every way to solve, see SolveEveryWay), with larger random games, larger inventories and much longer plans than the brute force search can handle.
        /// It is aimed at the hard case: plans that want more of the owned Monsters than the player owns, so that the Solver has to decide where to use them.
        ///
        /// In the last three rows a good part of the recipes take two of one Monster (pairChance, in percent). Such recipes are common in the real games, where any two members of a family
        /// make something, and the first rows have next to none. They are what the two searches find hardest, each in its own way:
        /// - The count search's program gets by on half a recipe wherever the player has one Monster left over of the two that a recipe takes, and then costs less than any plan does.
        ///   That is what its cuts are for. In the first three rows together the count search makes fewer than a hundred cuts, and none of them from another cut.
        ///   In the row with seed 782 alone it makes more than two hundred, half of them from other cuts.
        /// - The label search missed plans in such games, until it was found out by these rows: where every Monster that it had to count was one that a plan cannot do without,
        ///   it took its own stand-in for "one from the inventory" for a plan that made every other plan pointless. So it reported a longer plan as the shortest, or none at all.
        ///   Game 173 of the row with seed 780 and game 284 of the row with seed 2000 are such games.
        /// </summary>
        [TestMethod]
        [DataRow(777, 500, 9, 16, 30, 10, 28, 7, 0)]
        [DataRow(778, 10, 12, 20, 18, 20, 45, 9, 0)]
        [DataRow(779, 60, 10, 14, 12, 25, 50, 8, 0)]
        [DataRow(780, 300, 9, 16, 30, 10, 28, 7, 40)]
        [DataRow(782, 100, 10, 14, 12, 25, 50, 8, 50)]
        [DataRow(2000, 300, 7, 11, 10, 10, 22, 6, 80)]
        public void TestSolveMatchesExhaustivePlans(int seed, int games, int minMonsters, int maxMonsters, int scoutChance, int minSyntheses, int maxSyntheses, int maxOwnedTypes, int pairChance)
        {
            const int MaxCost = 60;
            Random random = new(seed);
            int compared = 0;
            int contended = 0;
            int longPlans = 0;
            int hardPlans = 0;
            for (int game = 0; game < games; game++)
            {
                GameData gameData = CreateRandomGame(random, minMonsters, maxMonsters, scoutChance, minSyntheses, maxSyntheses, pairChance);
                Monster[] monsters = gameData.MonsterIdToMonster;
                HardMonsters.AssertSynthesesDropped(gameData, $"game {game}");
                for (int query = 0; query < 6; query++)
                {
                    int progressLevel = random.Next(2);
                    Dictionary<Monster, int> inventory = [];
                    int size = random.Next(1, maxOwnedTypes);
                    for (int i = 0; i < size; i++)
                    {
                        inventory[monsters[random.Next(monsters.Length)]] = random.Next(1, 4);
                    }
                    Monster target = monsters[random.Next(monsters.Length)];
                    if (inventory.ContainsKey(target))
                    {
                        continue;
                    }

                    string description = $"game {game}, query {query}, target {target.Name}, level {progressLevel}, inventory [{string.Join(", ", inventory.Select(pair => $"{pair.Key.Name} x{pair.Value}"))}]";
                    List<GameAction> actions = SolveEveryWay(gameData, inventory, target, progressLevel, description);
                    int expected = ExhaustivePlans(gameData, inventory, target, progressLevel, MaxCost);
                    if (expected < 0)
                    {
                        Assert.IsTrue(actions.Count == 0 || actions.Count > MaxCost, description);
                    }
                    else
                    {
                        Assert.HasCount(expected, actions, description);
                        compared++;
                        longPlans += expected >= 10 ? 1 : 0;
                        hardPlans += HardMonsters.CountHardAcquisitions(gameData, actions) > 0 ? 1 : 0;
                        // With a hundred times as many of every owned Monster, is the plan shorter? Then the inventory was too small for what the cheapest plan wants.
                        Dictionary<Monster, int> plenty = inventory.ToDictionary(pair => pair.Key, pair => pair.Value * 100);
                        contended += Solve(gameData, plenty, target, progressLevel).Count < expected ? 1 : 0;
                    }
                    if (actions.Count > 0)
                    {
                        AssertPlanWorks(gameData, inventory, target, progressLevel, actions);
                    }
                }
            }
            // Guards against the generator degenerating into trivial cases.
            Assert.IsGreaterThan(2 * games, compared);
            Assert.IsGreaterThan(0, contended);
            Assert.IsGreaterThan(0, longPlans);
            Assert.IsGreaterThan(0, hardPlans);
        }

        /// <summary>
        /// The fewest actions that put the target in the inventory, or -1 if that takes more than maxCost actions. Computed in a different way than BruteForce, that can handle much longer plans:
        /// for every Monster, collect every (cost, Monsters taken from the inventory) pair that some plan for that Monster has, until no new pairs turn up.
        /// The only pairs that are left out are the ones that are no better than another pair in any respect.
        /// </summary>
        private static int ExhaustivePlans(GameData gameData, Dictionary<Monster, int> inventory, Monster target, int progressLevel, int maxCost)
        {
            int monsterCount = gameData.MonsterIdToMonster.Length;
            int[] owned = new int[monsterCount];
            foreach ((Monster monster, int count) in inventory)
            {
                owned[monster.ID] = count;
            }
            List<(int Cost, int[] Used)>[] plans = new List<(int Cost, int[] Used)>[monsterCount];
            foreach (Monster monster in gameData.MonsterIdToMonster)
            {
                plans[monster.ID] = [];
                if (owned[monster.ID] > 0)
                {
                    int[] used = new int[monsterCount];
                    used[monster.ID] = 1;
                    plans[monster.ID].Add((0, used));
                }
                if (Enum.GetValues<AcquireType>().Any(acquireType => CanAcquire(gameData, monster, acquireType, progressLevel)))
                {
                    plans[monster.ID].Add((1, new int[monsterCount]));
                }
            }
            List<(int Result, int[] Ingredients)> synths = gameData.SynthIdToSynth
                .Select(synth => (synth.Result.ID, synth.GetIngredients().Select(monster => monster.ID).ToArray()))
                .ToList();

            static bool NoWorse((int Cost, int[] Used) a, (int Cost, int[] Used) b) => a.Cost <= b.Cost && a.Used.Zip(b.Used).All(pair => pair.First <= pair.Second);

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach ((int result, int[] ingredients) in synths)
                {
                    // Every way to pick one plan per ingredient, that the inventory allows.
                    List<(int Cost, int[] Used)> combinations = [(1, new int[monsterCount])];
                    foreach (int ingredient in ingredients)
                    {
                        List<(int Cost, int[] Used)> extended = [];
                        foreach ((int cost, int[] used) in combinations)
                        {
                            foreach ((int planCost, int[] planUsed) in plans[ingredient])
                            {
                                int[] total = used.Zip(planUsed, (a, b) => a + b).ToArray();
                                if (cost + planCost <= maxCost && total.Zip(owned).All(pair => pair.First <= pair.Second))
                                {
                                    extended.Add((cost + planCost, total));
                                }
                            }
                        }
                        combinations = extended;
                    }
                    foreach ((int Cost, int[] Used) combination in combinations)
                    {
                        if (!plans[result].Any(plan => NoWorse(plan, combination)))
                        {
                            plans[result].RemoveAll(plan => NoWorse(combination, plan));
                            plans[result].Add(combination);
                            changed = true;
                        }
                    }
                }
            }
            return plans[target.ID].Count == 0 ? -1 : plans[target.ID].Min(plan => plan.Cost);
        }

        /// <summary>
        /// The fewest actions that put the target in the inventory with a list of Syntheses, found by trying everything, or -1 if that takes more than maxDepth actions.
        /// </summary>
        private static int BruteForce(GameData gameData, List<(int Result, int[] Ingredients)> synths, Dictionary<Monster, int> inventory, Monster target, int progressLevel, int maxDepth)
        {
            int monsterCount = gameData.MonsterIdToMonster.Length;
            List<int> acquirable = gameData.MonsterIdToMonster
                .Where(monster => Enum.GetValues<AcquireType>().Any(acquireType => CanAcquire(gameData, monster, acquireType, progressLevel)))
                .Select(monster => monster.ID)
                .ToList();

            byte[] start = new byte[monsterCount];
            foreach ((Monster monster, int count) in inventory)
            {
                start[monster.ID] = (byte)count;
            }
            HashSet<string> seen = [Convert.ToBase64String(start)];
            List<byte[]> frontier = [start];
            for (int depth = 1; depth <= maxDepth; depth++)
            {
                List<byte[]> next = [];
                foreach (byte[] state in frontier)
                {
                    foreach (int monster in acquirable)
                    {
                        if (monster == target.ID)
                        {
                            return depth;
                        }
                        byte[] child = (byte[])state.Clone();
                        child[monster]++;
                        if (seen.Add(Convert.ToBase64String(child)))
                        {
                            next.Add(child);
                        }
                    }
                    foreach ((int result, int[] ingredients) in synths)
                    {
                        byte[] child = (byte[])state.Clone();
                        bool possible = true;
                        foreach (int ingredient in ingredients)
                        {
                            if (child[ingredient] == 0)
                            {
                                possible = false;
                                break;
                            }
                            child[ingredient]--;
                        }
                        if (!possible)
                        {
                            continue;
                        }
                        if (result == target.ID)
                        {
                            return depth;
                        }
                        child[result]++;
                        if (seen.Add(Convert.ToBase64String(child)))
                        {
                            next.Add(child);
                        }
                    }
                }
                frontier = next;
            }
            return -1;
        }

        /// <summary>
        /// A small made up game: a handful of Monsters of two families and three ranks, two locations, and random recipes of every shape.
        /// One in four of the Monsters that can be scouted is hard to scout, and the ones that can neither be scouted nor made are specially obtained, so there are hard Monsters of every kind.
        /// With a pairChance, that many in a hundred of the 2 ingredient recipes take the same ingredient twice.
        /// </summary>
        private static GameData CreateRandomGame(Random random, int minMonsters = 6, int maxMonsters = 10, int scoutChance = 45, int minSyntheses = 4, int maxSyntheses = 12, int pairChance = 0)
        {
            const int familyCount = 2;
            const int rankCount = 3;
            // The json ID of the placeholder for "any Monster of this family and rank".
            static int Placeholder(int family, int rank) => 1000 + family * 10 + rank;

            int monsterCount = random.Next(minMonsters, maxMonsters);
            List<MonsterJson> monstersJson = [];
            List<MonsterLocationJson> monsterLocationsJson = [];
            List<HardToScoutJson> hardToScoutJson = [];
            for (int i = 0; i < monsterCount; i++)
            {
                string name = $"M{i}";
                monstersJson.Add(new MonsterJson(i + 1, random.Next(1, familyCount + 1), random.Next(1, rankCount + 1), i + 1, name, name, null));
                int roll = random.Next(100);
                if (roll < scoutChance)
                {
                    // Scoutable from the start, or only after the second area is unlocked.
                    int locationId = roll < scoutChance * 2 / 3 ? 1 : 2;
                    monsterLocationsJson.Add(new MonsterLocationJson(i + 1, i + 1, locationId, null, null, null, null, false, null));
                    if (random.Next(100) < 25)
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

            int Ingredient()
            {
                if (random.Next(100) < 30)
                {
                    int family = random.Next(familyCount) + 1;
                    return Placeholder(family, random.Next(rankCount) + 1);
                }
                return Monster();
            }

            List<MonsterSynthesisJson> synthesesJson = [];
            int synthCount = random.Next(minSyntheses, maxSyntheses);
            for (int i = 0; i < synthCount; i++)
            {
                int result = Monster();
                if (random.Next(100) < 12)
                {
                    int grandparent1A = Monster();
                    int grandparent1B = Monster();
                    int grandparent2A = Monster();
                    int grandparent2B = Monster();
                    synthesesJson.Add(new MonsterSynthesisJson(i + 1, result, null, null, grandparent1A, grandparent1B, grandparent2A, grandparent2B));
                }
                else
                {
                    int parent1 = Ingredient();
                    // Without a pair chance nothing is drawn for it, so that the games of the tests that have none stay what they were.
                    int parent2 = pairChance > 0 && random.Next(100) < pairChance ? parent1 : Ingredient();
                    synthesesJson.Add(new MonsterSynthesisJson(i + 1, result, parent1, parent2, null, null, null, null));
                }
            }

            List<LocationJson> locationsJson = [new(1, "L0", "l0"), new(2, "L1", "l1")];
            List<LocationProgression> locationProgressionsJson = [new("L0", 1), new("L1", 2)];
            return GameDataBuilder.Build(Game.Dqm3, new GameJson(monstersJson, synthesesJson, monsterLocationsJson, locationsJson, locationProgressionsJson, [], [], [], [], [], [], hardToScoutJson));
        }
    }
}
