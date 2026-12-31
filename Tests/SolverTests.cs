using System;
using System.Collections.Generic;
using System.Linq;
using Yggdrasil.Json;
using Yggdrasil.Main;
using static Yggdrasil.Json.GameJsonUtils;
using static Yggdrasil.Json.HardToScoutJsonUtils;
using static Yggdrasil.Json.LocationJsonUtils;
using static Yggdrasil.Json.LocationProgressionJsonUtils;
using static Yggdrasil.Json.MonsterJsonUtils;
using static Yggdrasil.Json.MonsterLocationJsonUtils;
using static Yggdrasil.Json.MonsterSynthesisJsonUtils;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverIndexUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Tests
{
    [TestClass]
    public sealed class SolverTests
    {
        private static readonly Lazy<GameData> s_gameData = new(() => GameDataUtils.GetGameData(Game.Dqm3));
        private static readonly Lazy<GameData> s_dqm4 = new(() => GameDataUtils.GetGameData(Game.Dqm4));

        private static GameData RealGameData => s_gameData.Value;

        private static GameData GetData(Game game) => game == Game.Dqm3 ? s_gameData.Value : s_dqm4.Value;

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
        /// Follows a plan to its end. After every action the plan is solved again for the inventory as it is then, and that must give what was left of the plan, in the same order,
        /// at what the plan cost before less the cost of the action.
        /// Also solves with that cost given (which is how the web app asks after a step is ticked off): that must make no difference to the answer.
        /// Returns the number of actions.
        /// </summary>
        private static int AssertSolveAgreesWithItself(GameData gameData, Dictionary<Monster, int> inventory, Monster target, int progressLevel)
        {
            Dictionary<Monster, int> current = new(inventory);
            Solution first = SolveWithLimit(gameData, current, target, progressLevel, long.MaxValue);
            Assert.IsTrue(first.IsBest);
            List<GameAction> plan = first.Actions;
            int length = plan.Count;
            int cost = first.Cost;
            for (int done = 1; done <= length; done++)
            {
                string description = $"{target.Name} at level {progressLevel}, after {done} of {length} actions ({Describe(plan[0])})";
                cost -= GetActionCost(gameData, plan[0], progressLevel);
                Apply(current, plan[0]);
                List<GameAction> rest = plan.GetRange(1, plan.Count - 1);

                Solution again = SolveWithLimit(gameData, current, target, progressLevel, long.MaxValue);
                Assert.IsTrue(again.IsBest, description);
                Assert.AreEqual(cost, again.Cost, description);
                CollectionAssert.AreEqual(rest.Select(Describe).ToList(), again.Actions.Select(Describe).ToList(), description);

                Solution known = SolveWithLimit(gameData, current, target, progressLevel, long.MaxValue, cost);
                Assert.IsTrue(known.IsBest, description);
                CollectionAssert.AreEqual(again.Actions, known.Actions, description);
                plan = again.Actions;
            }
            Assert.AreEqual(0, cost);
            Assert.IsGreaterThan(0, current.GetValueOrDefault(target));
            return length;
        }

        /// <summary>
        /// The Solver agrees with itself: when the player does the first action of a plan and the plan is solved again, the answer is the rest of that plan.
        /// The web app relies on this. It solves again after every step that the player ticks off, and the steps that are left should not be rearranged by that.
        ///
        /// This holds for every plan that is the from-scratch plan with the player's own Monsters taken out of it (see SolverUtils.SolveWithLimit), so for every plan that starts
        /// from an inventory that cannot shorten it. Here: random targets with nothing owned, in both games, and the plan that this was first seen to go wrong for.
        /// With an inventory that offers other ways to the target, the Solver can settle on another plan of the same cost after a step. That is not tested for here.
        ///
        /// Some of the plans have hard acquisitions in them. Those are the ones where a Monster that was just acquired at great cost is, one solve later, a Monster in the inventory.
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
                List<GameAction> actions = Solve(gameData, [], target, progressLevel);
                if (actions.Count is < 6 or > 100)
                {
                    continue;
                }
                plans++;
                hardPlans += HardMonsters.CountHardAcquisitions(gameData, actions) > 0 ? 1 : 0;
                Assert.AreEqual(actions.Count, AssertSolveAgreesWithItself(gameData, [], target, progressLevel));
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
        /// A caller that knows what the best plan costs gets the same plan as one that does not, whatever the search limit: knowing the cost only ends the search sooner.
        /// A cost that is too low, or that no plan can have, changes nothing at all.
        /// </summary>
        [TestMethod]
        public void TestSolveWithKnownCost()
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
                Assert.IsTrue(exact.IsBest, description);
                int cost = exact.Cost;

                foreach (long searchLimit in new long[] { 0, 1000, 100_000, long.MaxValue })
                {
                    Solution plain = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimit);
                    Solution known = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimit, cost);
                    CollectionAssert.AreEqual(plain.Actions, known.Actions, $"{description}, limit {searchLimit}");
                    Assert.AreEqual(plain.Cost, known.Cost, $"{description}, limit {searchLimit}");
                    // With the cost known, a plan of that cost needs no proof.
                    Assert.AreEqual(plain.IsBest || plain.Cost == cost, known.IsBest, $"{description}, limit {searchLimit}");
                }
                foreach (int wrongCost in new[] { cost - 1, UnknownCost, -7, int.MaxValue })
                {
                    if (wrongCost == 0 && cost == 0)
                    {
                        continue;
                    }
                    Solution other = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue, wrongCost);
                    Assert.IsTrue(other.IsBest, $"{description}, known cost {wrongCost}");
                    CollectionAssert.AreEqual(exact.Actions, other.Actions, $"{description}, known cost {wrongCost}");
                }
            }
        }

        /// <summary>
        /// With an empty inventory, every obtainable Monster must cost exactly its precomputed from-scratch cost, and the plan must work.
        /// And the plan must be the one that avoids hard acquisitions at any price: it has the fewest that any plan can have, and of the plans with that many it is the shortest.
        /// What that takes is worked out here without any weights (HardMonsters.FromScratch), so this is also the test that the Solver's weights are heavy enough.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, new[] { 0, 9, 20, 34 })]
        [DataRow(Game.Dqm4, new[] { 0, 1, 19, 37 })]
        public void TestSolveEveryMonsterFromScratch(Game game, int[] progressLevels)
        {
            GameData gameData = GetData(game);
            int[] hardness = gameData.SolverIndex.Hardness;
            foreach (int progressLevel in progressLevels)
            {
                int[] scratchCosts = gameData.SolverIndex.ScratchCosts[progressLevel];
                (int Hard, int Actions)?[] expected = HardMonsters.FromScratch(gameData, progressLevel);
                foreach (Monster target in gameData.MonsterIdToMonster)
                {
                    string description = $"{target.Name} at level {progressLevel}";
                    Solution solution = SolveWithLimit(gameData, [], target, progressLevel, long.MaxValue);
                    Assert.IsTrue(solution.IsBest, description);
                    if (expected[target.ID] is not (int hard, int count))
                    {
                        Assert.IsEmpty(solution.Actions, description);
                        Assert.AreEqual(Unobtainable, scratchCosts[target.ID], description);
                        continue;
                    }
                    Assert.HasCount(count, solution.Actions, description);
                    Assert.AreEqual(hard, HardMonsters.CountHardAcquisitions(gameData, solution.Actions), description);
                    Assert.AreEqual(scratchCosts[target.ID], solution.Cost, description);
                    Assert.AreEqual(HardMonsters.SolverCost(gameData, hardness, solution.Actions, target), solution.Cost, description);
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
        /// Hard Monsters that the player owns. A plan uses one where it would otherwise have to go and get one, and for nothing else:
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
                Assert.IsTrue(solution.IsBest);
                AssertPlanWorks(gameData, inventory, target, progressLevel, solution.Actions);
                Assert.AreEqual(HardMonsters.SolverCost(gameData, hardness, solution.Actions, target), solution.Cost);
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

            // A Metal King Slime can be scouted, or made out of two Liquid Metal Slimes. Scouting takes one hard acquisition where the other way takes two, so that is the plan.
            // But two Liquid Metal Slimes that the player has make one without any, and so do four Metal Slimes.
            Assert.AreEqual("Scout Metal King Slime", string.Join(" | ", Plan(metalKingSlime, LastLevel).Select(Describe)));
            Assert.AreEqual("Metal King Slime = Liquid Metal Slime + Liquid Metal Slime", string.Join(" | ", Plan(metalKingSlime, LastLevel, (liquidMetalSlime, 2)).Select(Describe)));
            Assert.AreEqual("Liquid Metal Slime = Metal Slime + Metal Slime | Liquid Metal Slime = Metal Slime + Metal Slime | Metal King Slime = Liquid Metal Slime + Liquid Metal Slime",
                string.Join(" | ", Plan(metalKingSlime, LastLevel, (metalSlime, 4)).Select(Describe)));
            // One Liquid Metal Slime does not help: the other one would have to be scouted, which is no better than scouting the Metal King Slime, and the player keeps theirs.
            Assert.AreEqual("Scout Metal King Slime", string.Join(" | ", Plan(metalKingSlime, LastLevel, (liquidMetalSlime, 1)).Select(Describe)));
            // Where Metal King Slimes cannot be scouted yet, it does: four Metal Slimes to scout become two.
            Assert.AreEqual(4, HardMonsters.CountHardAcquisitions(gameData, Plan(metalKingSlime, 15)));
            Assert.AreEqual(2, HardMonsters.CountHardAcquisitions(gameData, Plan(metalKingSlime, 15, (liquidMetalSlime, 1))));

            // The other way round: hard Monsters in the inventory change nothing about a plan that has no need for them.
            // A Metal King Slime fits wherever a recipe takes any Monster of the Slime family, and so did the plans, before hard acquisitions had a weight.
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
        /// Random inventories on the real game: every plan must work and be proven to be the best, and owning Monsters must never make a plan cost more.
        /// The rows differ in how many different Monsters an inventory holds at most, and how many of each. The large inventories are the hard ones for the Solver:
        /// they hold dozens of different Monsters that a plan wants more of than the player owns, and some of their targets cannot be made at all although every ingredient seems to be within reach.
        ///
        /// The expected numbers are the number of queries, the total length of all plans, and the number of hard acquisitions in them. They are regression values, from when the Solver's two exact searches
        /// were checked against each other on these inventories. A total only changes if some plan changes, so like the counts in Tests.cs it has to be derived again when the game data changes, and only then.
        /// </summary>
        [TestMethod]
        [DataRow(12345, 25, 4, 2350, 12899, 211)]
        [DataRow(2, 25, 4, 2336, 14319, 303)]
        [DataRow(1, 60, 6, 2275, 10197, 269)]
        [DataRow(9, 150, 2, 2073, 7705, 145)]
        public void TestSolveRandomInventories(int seed, int maxOwnedTypes, int maxOwnedCount, int expectedQueries, int expectedActions, int expectedHardAcquisitions)
        {
            GameData gameData = RealGameData;
            int[] hardness = gameData.SolverIndex.Hardness;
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
                    string description = $"round {round}, target {target.Name}, level {progressLevel}";
                    Solution solution = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue);
                    Assert.IsTrue(solution.IsBest, description);
                    List<GameAction> actions = solution.Actions;
                    int scratchCost = gameData.SolverIndex.ScratchCosts[progressLevel][target.ID];
                    solved++;
                    totalActions += actions.Count;
                    totalHardAcquisitions += HardMonsters.CountHardAcquisitions(gameData, actions);
                    Assert.AreEqual(HardMonsters.SolverCost(gameData, hardness, actions, target), solution.Cost, description);
                    if (actions.Count > 0)
                    {
                        AssertPlanWorks(gameData, inventory, target, progressLevel, actions);
                        Assert.IsLessThanOrEqualTo(scratchCost, solution.Cost, description);
                    }
                    else
                    {
                        Assert.AreEqual(Unobtainable, scratchCost, description);
                    }
                }
            }
            Assert.AreEqual(expectedQueries, solved);
            Assert.AreEqual(expectedActions, totalActions);
            Assert.AreEqual(expectedHardAcquisitions, totalHardAcquisitions);
        }

        /// <summary>
        /// The search limit only decides how hard the search tries: with any limit the plan works, a plan that is reported as the best costs what the one found without a limit costs,
        /// and no plan costs less than that one.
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
                Assert.IsTrue(exact.IsBest);
                foreach (long searchLimit in new long[] { 0, 1000, 100_000 })
                {
                    Solution limited = SolveWithLimit(gameData, inventory, target, progressLevel, searchLimit);
                    if (limited.Actions.Count > 0)
                    {
                        AssertPlanWorks(gameData, inventory, target, progressLevel, limited.Actions);
                        Assert.IsGreaterThanOrEqualTo(exact.Cost, limited.Cost);
                    }
                    if (limited.IsBest)
                    {
                        Assert.AreEqual(exact.Cost, limited.Cost);
                    }
                    unproven += limited.IsBest ? 0 : 1;
                }
            }
            // Guards against the limit never being reached, which would make this test pointless.
            Assert.IsGreaterThan(0, unproven);
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => SolveWithLimit(gameData, [], monsters[0], 0, -1));
        }

        /// <summary>
        /// Solves with both of the Solver's exact searches together, which is what Solve does, and with each of them on its own (see SolverUtils.ExactSearch).
        /// Every one of them must prove its plan to be the best, so all plans must cost the same, and all must work. Returns what Solve gives.
        ///
        /// The cost that the Solver reports must be what the plan costs when that is counted the way it is put in words (HardMonsters.SolverCost), with a hardness that is worked out here.
        /// </summary>
        private static Solution SolveEveryWay(GameData gameData, int[] hardness, Dictionary<Monster, int> inventory, Monster target, int progressLevel, string description)
        {
            Solution solution = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue);
            Assert.IsTrue(solution.IsBest, description);
            CollectionAssert.AreEqual(solution.Actions, Solve(gameData, inventory, target, progressLevel), description);
            foreach (ExactSearch exactSearch in new[] { ExactSearch.Both, ExactSearch.Labels, ExactSearch.WideLabels, ExactSearch.Counts })
            {
                Solution other = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue, exactSearch);
                Assert.IsTrue(other.IsBest, $"{description}, {exactSearch}");
                Assert.AreEqual(solution.Cost, other.Cost, $"{description}, {exactSearch}");
                Assert.AreEqual(HardMonsters.SolverCost(gameData, hardness, other.Actions, target), other.Cost, $"{description}, {exactSearch}");
                Assert.AreEqual(other.Cost, other.Actions.Sum(action => GetActionCost(gameData, action, progressLevel)), $"{description}, {exactSearch}");
                if (other.Actions.Count > 0)
                {
                    AssertPlanWorks(gameData, inventory, target, progressLevel, other.Actions);
                }
                // Knowing the cost of the answer must not change it (see SolveWithLimit).
                Solution known = SolveWithLimit(gameData, inventory, target, progressLevel, long.MaxValue, solution.Cost, exactSearch);
                Assert.IsTrue(known.IsBest, $"{description}, {exactSearch}, known cost");
                CollectionAssert.AreEqual(other.Actions, known.Actions, $"{description}, {exactSearch}, known cost");
            }
            return solution;
        }

        /// <summary>
        /// The exactness test. Generates small random games, and compares the Solver (see SolveEveryWay) against a search over every possible sequence of actions.
        /// The games are small enough for that search to be feasible, but have everything the real game has:
        /// specific and family based recipes, 4 ingredient recipes, Monsters that unlock later, Monsters that are hard to get, and inventories too small for what the cheapest plan wants.
        /// </summary>
        [TestMethod]
        public void TestSolveMatchesBruteForce()
        {
            const int MaxDepth = 7;
            Random random = new(2026);
            int compared = 0;
            int nonTrivial = 0;
            int hardPlans = 0;
            int longerPlans = 0;
            int sparingPlans = 0;
            for (int game = 0; game < 600; game++)
            {
                GameData gameData = CreateRandomGame(random);
                Monster[] monsters = gameData.MonsterIdToMonster;
                int[] hardness = HardMonsters.ComputeHardness(gameData);
                CollectionAssert.AreEqual(hardness, gameData.SolverIndex.Hardness, $"game {game}");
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
                    Solution solution = SolveEveryWay(gameData, hardness, inventory, target, progressLevel, description);
                    List<GameAction> actions = solution.Actions;
                    (int expected, int fewestActions) = BruteForce(gameData, hardness, inventory, target, progressLevel, MaxDepth);
                    if (expected < 0)
                    {
                        Assert.IsTrue(actions.Count == 0 || actions.Count > MaxDepth, description);
                    }
                    else if (actions.Count > MaxDepth)
                    {
                        // The best plan is longer than the search went. It still has to beat everything that the search did find.
                        Assert.IsLessThan(expected, solution.Cost, description);
                    }
                    else
                    {
                        Assert.AreEqual(expected, solution.Cost, description);
                        compared++;
                        nonTrivial += actions.Count > 1 && inventory.Count > 0 ? 1 : 0;
                        hardPlans += HardMonsters.CountHardAcquisitions(gameData, actions) > 0 ? 1 : 0;
                        // The plans that the weights are there for: not the shortest one, because that one takes a hard acquisition more or uses up more of the player's hard Monsters.
                        longerPlans += actions.Count > fewestActions ? 1 : 0;
                        sparingPlans += actions.Count > fewestActions && HardMonsters.CountHardAcquisitions(gameData, actions) == 0 ? 1 : 0;
                    }
                    if (actions.Count > 0)
                    {
                        AssertPlanWorks(gameData, inventory, target, progressLevel, actions);
                    }
                }
            }
            // Guards against the generator degenerating into trivial cases.
            Assert.IsGreaterThan(1000, compared);
            Assert.IsGreaterThan(300, nonTrivial);
            Assert.IsGreaterThan(100, hardPlans);
            Assert.IsGreaterThan(20, longerPlans);
            Assert.IsGreaterThan(5, sparingPlans);
        }

        /// <summary>
        /// A second exactness test (again of every way to solve, see SolveEveryWay), with larger random games, larger inventories and much longer plans than the brute force search can handle.
        /// It is aimed at the hard case: plans that want more of the owned Monsters than the player owns, so that the Solver has to decide where to use them.
        /// </summary>
        [TestMethod]
        [DataRow(777, 500, 9, 16, 30, 10, 28, 7)]
        [DataRow(778, 10, 12, 20, 18, 20, 45, 9)]
        [DataRow(779, 60, 10, 14, 12, 25, 50, 8)]
        public void TestSolveMatchesExhaustivePlans(int seed, int games, int minMonsters, int maxMonsters, int scoutChance, int minSyntheses, int maxSyntheses, int maxOwnedTypes)
        {
            // Room for 60 actions and 16 hard acquisitions. In these games most of what can be acquired is hard to get, so a long plan has many.
            const int MaxPlanCost = 60 + (16 * HardAcquisitionWeight);
            Random random = new(seed);
            int compared = 0;
            int contended = 0;
            int longPlans = 0;
            int hardPlans = 0;
            for (int game = 0; game < games; game++)
            {
                GameData gameData = CreateRandomGame(random, minMonsters, maxMonsters, scoutChance, minSyntheses, maxSyntheses);
                Monster[] monsters = gameData.MonsterIdToMonster;
                int[] hardness = HardMonsters.ComputeHardness(gameData);
                CollectionAssert.AreEqual(hardness, gameData.SolverIndex.Hardness, $"game {game}");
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
                    Solution solution = SolveEveryWay(gameData, hardness, inventory, target, progressLevel, description);
                    List<GameAction> actions = solution.Actions;
                    int expected = ExhaustivePlans(gameData, hardness, inventory, target, progressLevel, MaxPlanCost);
                    if (expected < 0)
                    {
                        Assert.IsTrue(actions.Count == 0 || solution.Cost > MaxPlanCost, description);
                    }
                    else
                    {
                        Assert.AreEqual(expected, solution.Cost, description);
                        compared++;
                        longPlans += actions.Count >= 10 ? 1 : 0;
                        hardPlans += HardMonsters.CountHardAcquisitions(gameData, actions) > 0 ? 1 : 0;
                        // With a hundred times as many of every owned Monster, is the plan cheaper? Then the inventory was too small for what the cheapest plan wants.
                        Dictionary<Monster, int> plenty = inventory.ToDictionary(pair => pair.Key, pair => pair.Value * 100);
                        contended += SolveWithLimit(gameData, plenty, target, progressLevel, long.MaxValue).Cost < expected ? 1 : 0;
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
        /// The lowest cost at which the target can be put in the inventory (counted per action, as the Solver reports it), or -1 if that costs more than maxCost.
        /// Computed in a different way than BruteForce, that can handle much longer plans:
        /// for every Monster, collect every (cost, Monsters taken from the inventory) pair that some plan for that Monster has, until no new pairs turn up.
        /// The only pairs that are left out are the ones that are no better than another pair in any respect.
        /// </summary>
        private static int ExhaustivePlans(GameData gameData, int[] hardness, Dictionary<Monster, int> inventory, Monster target, int progressLevel, int maxCost)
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
                if (HardMonsters.Acquisition(gameData, monster, progressLevel) is AcquireType acquireType)
                {
                    plans[monster.ID].Add((HardMonsters.ActionCost(gameData, hardness, new AcquireAction(monster, acquireType)), new int[monsterCount]));
                }
            }
            List<(int Result, int[] Ingredients, int Cost)> synths = gameData.SynthIdToSynth
                .Select(synth => (synth.Result.ID, synth.GetIngredients().Select(monster => monster.ID).ToArray(), HardMonsters.ActionCost(gameData, hardness, new SynthAction(synth))))
                .ToList();

            static bool NoWorse((int Cost, int[] Used) a, (int Cost, int[] Used) b) => a.Cost <= b.Cost && a.Used.Zip(b.Used).All(pair => pair.First <= pair.Second);

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach ((int result, int[] ingredients, int synthCost) in synths)
                {
                    // Every way to pick one plan per ingredient, that the inventory allows.
                    List<(int Cost, int[] Used)> combinations = [(synthCost, new int[monsterCount])];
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
        /// The lowest cost at which at most maxDepth actions put the target in the inventory (counted per action, as the Solver reports it), found by trying everything, or -1 if no such list of actions does.
        /// Also the length of the shortest list that does, whatever it costs: before hard acquisitions had a weight, that was the answer.
        ///
        /// The search goes one action deeper at a time. An inventory is looked at again when a later, longer way to get to it turns out to be cheaper.
        /// </summary>
        private static (int Cost, int FewestActions) BruteForce(GameData gameData, int[] hardness, Dictionary<Monster, int> inventory, Monster target, int progressLevel, int maxDepth)
        {
            int monsterCount = gameData.MonsterIdToMonster.Length;
            List<(int Monster, int Cost)> acquirable = gameData.MonsterIdToMonster
                .Where(monster => HardMonsters.Acquisition(gameData, monster, progressLevel) != null)
                .Select(monster => (monster.ID, HardMonsters.ActionCost(gameData, hardness, new AcquireAction(monster, HardMonsters.Acquisition(gameData, monster, progressLevel)!.Value))))
                .ToList();
            List<(int Result, int[] Ingredients, int Cost)> synths = gameData.SynthIdToSynth
                .Select(synth => (synth.Result.ID, synth.GetIngredients().Select(monster => monster.ID).ToArray(), HardMonsters.ActionCost(gameData, hardness, new SynthAction(synth))))
                .ToList();

            byte[] start = new byte[monsterCount];
            foreach ((Monster monster, int count) in inventory)
            {
                start[monster.ID] = (byte)count;
            }
            // The lowest cost at which each inventory has been reached so far. Reaching it again later is only of interest at a lower cost.
            Dictionary<string, int> reached = new() { [Convert.ToBase64String(start)] = 0 };
            List<(byte[] State, int Cost)> frontier = [(start, 0)];
            int best = int.MaxValue;
            int fewestActions = -1;
            for (int depth = 1; depth <= maxDepth; depth++)
            {
                Dictionary<string, (byte[] State, int Cost)> next = [];

                void Reach(byte[] child, int made, int cost)
                {
                    if (made == target.ID)
                    {
                        // Costs only go up from here, so nothing that gets the target is worth going on from.
                        best = Math.Min(best, cost);
                        fewestActions = fewestActions < 0 ? depth : fewestActions;
                        return;
                    }
                    string key = Convert.ToBase64String(child);
                    if (cost < best && (!reached.TryGetValue(key, out int known) || cost < known))
                    {
                        reached[key] = cost;
                        next[key] = (child, cost);
                    }
                }

                foreach ((byte[] state, int cost) in frontier)
                {
                    if (cost >= best)
                    {
                        continue;
                    }
                    foreach ((int monster, int acquireCost) in acquirable)
                    {
                        byte[] child = (byte[])state.Clone();
                        child[monster]++;
                        Reach(child, monster, cost + acquireCost);
                    }
                    foreach ((int result, int[] ingredients, int synthCost) in synths)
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
                        child[result]++;
                        Reach(child, result, cost + synthCost);
                    }
                }
                frontier = next.Values.ToList();
            }
            return (best == int.MaxValue ? -1 : best, fewestActions);
        }

        /// <summary>
        /// A small made up game: a handful of Monsters of two families and three ranks, two locations, and random recipes of every shape.
        /// One in four of the Monsters that can be scouted is hard to scout, and the ones that can neither be scouted nor made are specially obtained, so there are hard Monsters of every kind.
        /// </summary>
        private static GameData CreateRandomGame(Random random, int minMonsters = 6, int maxMonsters = 10, int scoutChance = 45, int minSyntheses = 4, int maxSyntheses = 12)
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
                    int parent2 = Ingredient();
                    synthesesJson.Add(new MonsterSynthesisJson(i + 1, result, parent1, parent2, null, null, null, null));
                }
            }

            List<LocationJson> locationsJson = [new(1, "L0", "l0"), new(2, "L1", "l1")];
            List<LocationProgression> locationProgressionsJson = [new("L0", 1), new("L1", 2)];
            return GameDataUtils.GetGameData(Game.Dqm3, new GameJson(monstersJson, synthesesJson, monsterLocationsJson, locationsJson, locationProgressionsJson, [], [], [], [], [], [], hardToScoutJson));
        }
    }
}
