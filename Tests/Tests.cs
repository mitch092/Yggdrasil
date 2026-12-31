using System;
using System.Collections.Generic;
using System.Linq;
using Yggdrasil.Json;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.PlannerUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Tests
{
    /// <summary>
    /// The data files and what is made of them. Most of these are exact counts, per game:
    /// they are expected to change when the json data or the rules in GameDataUtils and SolverIndexUtils change, and then have to be derived again on purpose.
    /// </summary>
    [TestClass]
    public sealed class Tests
    {
        private static readonly Lazy<GameData> s_dqm3 = new(() => GameDataUtils.GetGameData(Game.Dqm3));
        private static readonly Lazy<GameData> s_dqm4 = new(() => GameDataUtils.GetGameData(Game.Dqm4));

        private static GameData GetData(Game game) => game == Game.Dqm3 ? s_dqm3.Value : s_dqm4.Value;

        private static int CountAcquirable(GameData gameData, int progressLevel, AcquireType acquireType) =>
            gameData.MonsterIdToMonster.Count(monster => gameData.GetAcquireType(monster, progressLevel) == acquireType);

        [TestMethod]
        [DataRow(Game.Dqm3, 606)]
        [DataRow(Game.Dqm4, 660)]
        public void TestDeserializeMonsters(Game game, int expected)
        {
            Assert.HasCount(expected, MonsterJsonUtils.GetMonstersJson(game));
        }

        [TestMethod]
        [DataRow(Game.Dqm3, 714)]
        [DataRow(Game.Dqm4, 850)]
        public void TestDeserializeMonsterSyntheses(Game game, int expected)
        {
            Assert.HasCount(expected, MonsterSynthesisJsonUtils.GetMonsterSynthesesJson(game));
        }

        [TestMethod]
        [DataRow(Game.Dqm3, 1381)]
        [DataRow(Game.Dqm4, 385)]
        public void TestDeserializeMonsterLocations(Game game, int expected)
        {
            Assert.HasCount(expected, MonsterLocationJsonUtils.GetMonsterLocationsJson(game));
        }

        [TestMethod]
        [DataRow(Game.Dqm3, 35)]
        [DataRow(Game.Dqm4, 86)]
        public void TestDeserializeLocations(Game game, int expected)
        {
            Assert.HasCount(expected, LocationJsonUtils.GetLocationsJson(game));
        }

        [TestMethod]
        [DataRow(Game.Dqm3, 35)]
        [DataRow(Game.Dqm4, 38)]
        public void TestDeserializeLocationProgression(Game game, int expected)
        {
            Assert.HasCount(expected, LocationProgressionJsonUtils.GetLocationProgressionsJson(game));
        }

        /// <summary>
        /// DQM3 has seasons, weather and eggs. DQM4 has a time of day and an environment instead, and no eggs, so those tables are not there for it.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, 4, 2, 0, 0, 5, 5)]
        [DataRow(Game.Dqm4, 0, 0, 2, 3, 0, 0)]
        public void TestDeserializeSmallTables(Game game, int seasons, int weathers, int timesOfDay, int environments, int eggTypes, int eggGradeUnlocks)
        {
            Assert.HasCount(seasons, SeasonJsonUtils.GetSeasonsJson(game));
            Assert.HasCount(weathers, WeatherJsonUtils.GetWeathersJson(game));
            Assert.HasCount(timesOfDay, TimeOfDayJsonUtils.GetTimesOfDayJson(game));
            Assert.HasCount(environments, EnvironmentJsonUtils.GetEnvironmentsJson(game));
            Assert.HasCount(eggTypes, EggTypeJsonUtils.GetEggTypesJson(game));
            Assert.HasCount(eggGradeUnlocks, EggGradeUnlockJsonUtils.GetEggGradeUnlocksJson(game));
        }

        /// <summary>
        /// Every location of the progression table has to be a location of the game, or nothing could be scouted there.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3)]
        [DataRow(Game.Dqm4)]
        public void TestLocationProgressionNamesExist(Game game)
        {
            HashSet<string> names = LocationJsonUtils.GetLocationsJson(game).Select(location => location.Name).ToHashSet();
            foreach (LocationProgressionJsonUtils.LocationProgression progression in LocationProgressionJsonUtils.GetLocationProgressionsJson(game))
            {
                Assert.Contains(progression.Location, names);
            }
        }

        [TestMethod]
        [DataRow(Game.Dqm3, 526, 714, 144821, 35)]
        [DataRow(Game.Dqm4, 580, 850, 176756, 38)]
        public void TestGetGameData(Game game, int monsters, int recipes, int syntheses, int locations)
        {
            GameData gameData = GetData(game);
            Assert.AreEqual(game, gameData.Game);
            Assert.HasCount(monsters, gameData.MonsterIdToMonster);
            Assert.HasCount(monsters, gameData.MonsterNameToMonster);
            Assert.HasCount(monsters, gameData.MonsterIdToScoutSpots);
            Assert.HasCount(monsters, gameData.MonsterIdToEggSource);
            Assert.HasCount(monsters, gameData.ResultMonsterIdToRecipes);
            Assert.HasCount(monsters, gameData.SpecialIngredientMonsterIdToRecipes);
            Assert.HasCount(recipes, gameData.Recipes);
            Assert.HasCount(syntheses, gameData.SynthIdToSynth);
            Assert.HasCount(syntheses, gameData.SolverIndex.SynthResults);
            Assert.HasCount(locations, gameData.Locations);
            Assert.HasCount(locations, gameData.SolverIndex.AcquireKinds);
            for (int monsterId = 0; monsterId < monsters; monsterId++)
            {
                Assert.AreEqual(monsterId, gameData.MonsterIdToMonster[monsterId].ID);
                Assert.AreEqual(monsterId + 1, gameData.MonsterIdToMonster[monsterId].Number);
            }
            for (int level = 0; level < locations; level++)
            {
                Assert.AreEqual(level, gameData.Locations[level].ProgressLevel);
            }
        }

        /// <summary>
        /// How many Monsters can be acquired in each way once everything is unlocked, and how many can be scouted in the very first location.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, 213, 19, 1, 19)]
        [DataRow(Game.Dqm4, 203, 0, 7, 11)]
        public void TestAcquisition(Game game, int scoutable, int eggOnly, int speciallyObtained, int scoutableAtStart)
        {
            GameData gameData = GetData(game);
            int lastLevel = gameData.Locations.Length - 1;
            Assert.AreEqual(scoutable, CountAcquirable(gameData, lastLevel, AcquireType.Scout));
            Assert.AreEqual(eggOnly, CountAcquirable(gameData, lastLevel, AcquireType.Egg));
            Assert.AreEqual(speciallyObtained, CountAcquirable(gameData, lastLevel, AcquireType.Special));
            Assert.AreEqual(scoutableAtStart, CountAcquirable(gameData, 0, AcquireType.Scout));
            Assert.AreEqual(scoutable, gameData.MonsterIdToScoutSpots.Count(spots => spots.Length > 0));
            // With everything unlocked, every Monster of both games can be had.
            Assert.DoesNotContain(SolverIndexUtils.Unobtainable, gameData.SolverIndex.ScratchCosts[lastLevel]);
        }

        /// <summary>
        /// The number of recipe ingredients that are "any Monster of a family" instead of a Monster.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, 539)]
        [DataRow(Game.Dqm4, 553)]
        public void TestFamilyIngredients(Game game, int expected)
        {
            Assert.AreEqual(expected, GetData(game).Recipes.Sum(recipe => recipe.Ingredients.Count(ingredient => ingredient is FamilyIngredient)));
        }

        [TestMethod]
        public void TestParentsAreCanonical()
        {
            GameData gameData = GetData(Game.Dqm3);
            Monster slime = gameData.MonsterNameToMonster["Slime"];
            Monster dracky = gameData.MonsterNameToMonster["Dracky"];
            Assert.AreEqual(new Parents(slime, dracky, true, false), new Parents(dracky, slime, false, true));
            Assert.AreEqual(new Parents(slime, slime, true, false), new Parents(slime, slime, false, true));
            Assert.AreNotEqual(new Parents(slime, dracky, true, false), new Parents(slime, dracky, false, true));
            Assert.AreEqual(new Grandparents(slime, dracky, slime, dracky), new Grandparents(dracky, dracky, slime, slime));
        }

        [TestMethod]
        public void TestGetDuplicates()
        {
            GameData gamedata = GetData(Game.Dqm3);
            Monster kingSlime = gamedata.MonsterNameToMonster["King Slime"];
            SolverIndex index = gamedata.SolverIndex;
            Synthesis synth = gamedata.SynthIdToSynth[index.ProducedBy[index.ProducedByStarts[kingSlime.ID]]];
            Assert.AreEqual(kingSlime, synth.Result);
            Dictionary<Monster, int> kingSlimeIngredients = synth.IngredientCounts();
            Assert.HasCount(1, kingSlimeIngredients);
            Assert.AreEqual(gamedata.MonsterNameToMonster["Behemoth Slime"], kingSlimeIngredients.First().Key);
            Assert.AreEqual(2, kingSlimeIngredients.First().Value);
        }

        /// <summary>
        /// The Synthesis records are made on demand out of the SolverIndex. They have to agree with it, and with each other.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3)]
        [DataRow(Game.Dqm4)]
        public void TestSynthesesMatchIndex(Game game)
        {
            GameData gameData = GetData(game);
            SolverIndex index = gameData.SolverIndex;
            HashSet<Synthesis> distinct = [];
            int synthId = 0;
            foreach (Synthesis synth in gameData.SynthIdToSynth)
            {
                Assert.AreEqual(synthId, synth.ID);
                Assert.AreEqual(index.SynthResults[synthId], synth.Result.ID);
                int[] ingredients = synth.GetIngredients().Select(monster => monster.ID).ToArray();
                CollectionAssert.AreEqual(index.SynthIngredients.AsSpan(index.SynthIngredientStarts[synthId]..index.SynthIngredientStarts[synthId + 1]).ToArray().Select(id => (int)id).ToArray(), ingredients);
                Assert.DoesNotContain(synth.Result.ID, ingredients);
                // No two Syntheses are the same but for their ID.
                Assert.IsTrue(distinct.Add(synth with { ID = 0 }));
                synthId++;
            }
            // Syntheses are grouped by result, so the ones that make a Monster are a range.
            for (int i = 1; i < index.SynthResults.Length; i++)
            {
                Assert.IsLessThanOrEqualTo(index.SynthResults[i], index.SynthResults[i - 1]);
            }
        }

        [TestMethod]
        public void TestReverseSearch()
        {
            GameData gamedata = GetData(Game.Dqm3);
            Recipe[] recipes = gamedata.SpecialIngredientMonsterIdToRecipes[gamedata.MonsterNameToMonster["Behemoth Slime"].ID];
            HashSet<Monster> resultSet = recipes.Select(recipe => recipe.Result).ToHashSet();
            Assert.HasCount(3, recipes);
            Assert.HasCount(3, resultSet);
            Assert.Contains(gamedata.MonsterNameToMonster["King Slime"], resultSet);
            Assert.Contains(gamedata.MonsterNameToMonster["King Bubble Slime"], resultSet);
            Assert.Contains(gamedata.MonsterNameToMonster["Beshemoth Slime"], resultSet);
        }

        /// <summary>
        /// The reverse search shows a recipe the way the game states it: Harmour is a Phantom Fencer and any Monster of the Material family,
        /// and not one recipe per Material Monster.
        /// </summary>
        [TestMethod]
        public void TestReverseSearchKeepsConstraints()
        {
            GameData gamedata = GetData(Game.Dqm3);
            Monster phantomFencer = gamedata.MonsterNameToMonster["Phantom Fencer"];
            Recipe harmour = gamedata.SpecialIngredientMonsterIdToRecipes[phantomFencer.ID].Single(recipe => recipe.Result.Name == "Harmour");
            Assert.HasCount(2, harmour.Ingredients);
            Assert.Contains(new MonsterIngredient(phantomFencer), harmour.Ingredients);
            Assert.Contains(new FamilyIngredient(FamilyType.Material, RankType.Any), harmour.Ingredients);
            // The Solver's flattened view of the same recipe: one Synthesis per Material Monster that is not ranked above the Phantom Fencer.
            SolverIndex index = gamedata.SolverIndex;
            int harmourId = gamedata.MonsterNameToMonster["Harmour"].ID;
            List<Synthesis> withFencer = Enumerable.Range(index.ProducedByStarts[harmourId], index.ProducedByStarts[harmourId + 1] - index.ProducedByStarts[harmourId])
                .Select(i => gamedata.SynthIdToSynth[index.ProducedBy[i]])
                .Where(synth => synth.GetIngredients().Contains(phantomFencer))
                .ToList();
            // An egg-only Monster is left out as an ingredient, because Harmour can be made without one.
            int lastLevel = gamedata.Locations.Length - 1;
            int expected = gamedata.MonsterIdToMonster.Count(monster => monster.Family == FamilyType.Material && monster.Rank <= phantomFencer.Rank && monster.Name != "Harmour"
                && gamedata.GetAcquireType(monster, lastLevel) != AcquireType.Egg);
            Assert.HasCount(expected, withFencer);
            Assert.IsGreaterThan(1, expected);
        }

        /// <summary>
        /// Every recipe is listed under the Monster it makes, and under each Monster that it names, once.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3)]
        [DataRow(Game.Dqm4)]
        public void TestRecipeLists(Game game)
        {
            GameData gameData = GetData(game);
            Assert.AreEqual(gameData.Recipes.Length, gameData.ResultMonsterIdToRecipes.Sum(recipes => recipes.Length));
            foreach (Recipe recipe in gameData.Recipes)
            {
                Assert.AreSame(recipe, gameData.Recipes[recipe.ID]);
                Assert.Contains(recipe, gameData.ResultMonsterIdToRecipes[recipe.Result.ID]);
                Assert.IsTrue(recipe.Ingredients.Count is 2 or 4);
                foreach (Monster named in recipe.Ingredients.OfType<MonsterIngredient>().Select(ingredient => ingredient.Monster).Distinct())
                {
                    Assert.AreEqual(1, gameData.SpecialIngredientMonsterIdToRecipes[named.ID].Count(listed => ReferenceEquals(listed, recipe)));
                }
            }
        }

        /// <summary>
        /// DQM4 has five recipes that need the plus values of the parents to add up to something, e.g. Slime + Slime with +3 for a Behemoth Slime.
        /// The recipes are there for the reverse search, but the Solver cannot count what a plus value takes, and each of the five results can be made in another way,
        /// so none of them becomes a Synthesis.
        /// </summary>
        [TestMethod]
        public void TestPlusRecipes()
        {
            GameData gameData = GetData(Game.Dqm4);
            Assert.AreEqual(5, gameData.Recipes.Count(recipe => recipe.MinPlusTotal > 0));
            Assert.IsEmpty(gameData.SolverIndex.SynthMinPlusTotals);
            Monster slime = gameData.MonsterNameToMonster["Slime"];
            Monster behemothSlime = gameData.MonsterNameToMonster["Behemoth Slime"];
            Assert.IsTrue(gameData.ResultMonsterIdToRecipes[behemothSlime.ID].Any(recipe => recipe.MinPlusTotal == 3 && recipe.Ingredients.All(ingredient => ingredient is MonsterIngredient named && named.Monster == slime)));
            Assert.IsFalse(gameData.SynthIdToSynth.Any(synth => synth.Result == behemothSlime && synth.GetIngredients().All(monster => monster == slime)));
            Assert.AreEqual(0, GetData(Game.Dqm3).Recipes.Count(recipe => recipe.MinPlusTotal > 0));
        }

        [TestMethod]
        public void TestScoutSpots()
        {
            GameData dqm3 = GetData(Game.Dqm3);
            Assert.AreEqual("Season, Weather", string.Join(", ", dqm3.ConditionAxes.Select(axis => axis.Name)));
            Monster slime = dqm3.MonsterNameToMonster["Slime"];
            ScoutSpot[] spots = dqm3.MonsterIdToScoutSpots[slime.ID];
            Assert.AreEqual("Terrestria | Circle of Caprice - Lower Echelon | Circle of Temper - Middle Echelon", string.Join(" | ", spots.Select(spot => spot.Location.Name)));
            // A Slime is out in every season, but only when the sun shines.
            Assert.AreEqual("Sun", string.Join(" | ", dqm3.GetScoutNotes(spots[0])));
            Assert.HasCount(1, dqm3.GetScoutSpots(slime, 0));
            Assert.HasCount(2, dqm3.GetScoutSpots(slime, 6));
            Assert.HasCount(3, dqm3.GetScoutSpots(slime, 34));
            // Spots are in unlock order for every Monster.
            foreach (ScoutSpot[] monsterSpots in dqm3.MonsterIdToScoutSpots)
            {
                CollectionAssert.AreEqual(monsterSpots.OrderBy(spot => spot.Location.ProgressLevel).ToArray(), monsterSpots);
            }
            Assert.AreEqual("White", dqm3.MonsterIdToEggSource[slime.ID]?.Grade);
            Assert.AreEqual("Circle of Fortitude - Middle Echelon", dqm3.MonsterIdToEggSource[slime.ID]?.UnlockLocation?.Name);

            GameData dqm4 = GetData(Game.Dqm4);
            Assert.AreEqual("Time of day, Environment", string.Join(", ", dqm4.ConditionAxes.Select(axis => axis.Name)));
            ScoutSpot[] dqm4Spots = dqm4.MonsterIdToScoutSpots[dqm4.MonsterNameToMonster["Slime"].ID];
            Assert.AreEqual("The Parchland", dqm4Spots[0].Location.Name);
            Assert.AreEqual("Day | 70% chance", string.Join(" | ", dqm4.GetScoutNotes(dqm4Spots[0])));
            Assert.IsTrue(dqm4.MonsterIdToEggSource.All(egg => egg == null));
        }

        [TestMethod]
        public void TestSolverShellSlime()
        {
            GameData gameData = GetData(Game.Dqm3);
            List<GameAction> gameActions = SolverUtils.Solve(gameData, [], gameData.MonsterNameToMonster["Shell Slime"], 0).ToList();
            Assert.HasCount(3, gameActions);
        }

        [TestMethod]
        public void TestSolverKingSlime()
        {
            GameData gameData = GetData(Game.Dqm3);
            var dict = new Dictionary<Monster, int>();
            dict[gameData.MonsterNameToMonster["Behemoth Slime"]] = 1;
            List<GameAction> gameActions = SolverUtils.Solve(gameData, dict, gameData.MonsterNameToMonster["King Slime"], 0).ToList();
            Assert.HasCount(6, gameActions);
        }

        [TestMethod]
        public void TestSolverCorvus()
        {
            GameData gameData = GetData(Game.Dqm3);
            List<GameAction> gameActions = SolverUtils.Solve(gameData, [], gameData.MonsterNameToMonster["Corvus"], 2).ToList();
            Assert.IsNotEmpty(gameActions);
        }

        /// <summary>
        /// The Solver on the second game: the hardest Monster of all, from nothing.
        /// </summary>
        [TestMethod]
        public void TestSolverDqm4()
        {
            GameData gameData = GetData(Game.Dqm4);
            Monster lucifus = gameData.MonsterNameToMonster["Lucifus, Eagle of Death"];
            Solution solution = SolverUtils.SolveWithLimit(gameData, [], lucifus, gameData.Locations.Length - 1, long.MaxValue);
            Assert.IsTrue(solution.IsShortest);
            Assert.HasCount(1205, solution.Actions);
            Assert.AreEqual(new AcquireAction(gameData.MonsterNameToMonster["Slime"], AcquireType.Scout), SolverUtils.Solve(gameData, [], gameData.MonsterNameToMonster["Slime"], 0).Single());
        }

        /// <summary>
        /// A plan as the web app gets it: json in, json out. Doing its steps one by one must end with the target in the inventory,
        /// and after every step the plan for what is left must be exactly one step shorter.
        /// The web app passes that length along when it asks for the plan after a step, which must not change the answer.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, "King Slime", 3)]
        [DataRow(Game.Dqm3, "Nokturnus", 34)]
        [DataRow(Game.Dqm4, "King Slime", 4)]
        public void TestPlanStepByStep(Game game, string targetName, int progressLevel)
        {
            GameData gameData = GetData(game);
            Monster target = gameData.MonsterNameToMonster[targetName];
            Dictionary<int, int> inventory = new() { [gameData.MonsterNameToMonster["Slime"].ID] = 2, [gameData.MonsterNameToMonster["Dracky"].ID] = 1 };

            PlanResponse Solve(Dictionary<int, int> owned, int knownLength = SolverUtils.UnknownLength)
            {
                PlanRequest request = new(game, progressLevel, target.ID, owned.Keys.ToArray(), owned.Values.ToArray(), long.MaxValue, knownLength);
                PlanRequest? sent = RequestFromJson(ToJson(request));
                Assert.IsNotNull(sent);
                Assert.AreEqual(knownLength, sent.KnownLength);
                PlanResponse? received = ResponseFromJson(ToJson(Plan(gameData, sent)));
                Assert.IsNotNull(received);
                return received;
            }

            static string Describe(PlanStep step) => $"{step.Kind} {step.MonsterId} [{string.Join(",", step.IngredientIds)}] +{step.MinPlusTotal}";

            PlanResponse plan = Solve(inventory);
            Assert.IsTrue(plan.IsShortest);
            Assert.IsFalse(plan.TargetOwned);
            Assert.IsNotEmpty(plan.Steps);
            Assert.AreEqual(gameData.SolverIndex.ScratchCosts[progressLevel][target.ID], plan.ScratchCost);
            Assert.IsLessThanOrEqualTo(plan.ScratchCost, plan.Steps.Count);
            Assert.AreEqual(-1, plan.UnlockLevel);

            int left = plan.Steps.Count;
            while (left > 0)
            {
                PlanStep step = plan.Steps[0];
                Assert.IsTrue(step.Kind == StepKind.Synthesize ? step.IngredientIds.Length is 2 or 4 : step.IngredientIds.Length == 0);
                Dictionary<int, int>? next = ApplyStep(inventory, step);
                Assert.IsNotNull(next);
                inventory = next;
                plan = Solve(inventory);
                left--;
                Assert.HasCount(left, plan.Steps);
                Assert.IsTrue(plan.IsShortest);
                PlanResponse known = Solve(inventory, left);
                Assert.IsTrue(known.IsShortest);
                Assert.AreEqual(plan.TargetOwned, known.TargetOwned);
                CollectionAssert.AreEqual(plan.Steps.Select(Describe).ToList(), known.Steps.Select(Describe).ToList());
            }
            Assert.IsTrue(plan.TargetOwned);
            Assert.IsGreaterThan(0, inventory[target.ID]);
        }

        [TestMethod]
        public void TestPlanEdgeCases()
        {
            GameData gameData = GetData(Game.Dqm3);
            int corvus = gameData.MonsterNameToMonster["Corvus"].ID;
            // Corvus cannot be made in the first location. The plan says from where on it can.
            PlanResponse impossible = Plan(gameData, new PlanRequest(Game.Dqm3, 0, corvus, [], [], long.MaxValue));
            Assert.IsEmpty(impossible.Steps);
            Assert.IsTrue(impossible.IsShortest);
            Assert.IsFalse(impossible.TargetOwned);
            Assert.AreEqual(-1, impossible.ScratchCost);
            Assert.IsGreaterThan(0, impossible.UnlockLevel);
            Assert.AreEqual(impossible.UnlockLevel, GetUnlockLevel(gameData, gameData.MonsterIdToMonster[corvus]));
            Assert.AreEqual(SolverIndexUtils.Unobtainable, gameData.SolverIndex.ScratchCosts[impossible.UnlockLevel - 1][corvus]);
            Assert.AreNotEqual(SolverIndexUtils.Unobtainable, gameData.SolverIndex.ScratchCosts[impossible.UnlockLevel][corvus]);
            Assert.IsNotEmpty(Plan(gameData, new PlanRequest(Game.Dqm3, impossible.UnlockLevel, corvus, [], [], long.MaxValue)).Steps);

            // Owned already: nothing to do.
            PlanResponse owned = Plan(gameData, new PlanRequest(Game.Dqm3, 0, corvus, [corvus], [1], long.MaxValue));
            Assert.IsEmpty(owned.Steps);
            Assert.IsTrue(owned.TargetOwned);

            // Nonsense is ignored instead of thrown at the player.
            PlanResponse odd = Plan(gameData, new PlanRequest(Game.Dqm3, 999, gameData.MonsterNameToMonster["Slime"].ID, [-5, 100000, corvus], [3, 3, 0], long.MaxValue));
            Assert.HasCount(1, odd.Steps);
            Assert.AreEqual(StepKind.Scout, odd.Steps[0].Kind);
            Assert.IsEmpty(Plan(gameData, new PlanRequest(Game.Dqm3, 0, -1, [], [], long.MaxValue)).Steps);
            Assert.ThrowsExactly<ArgumentException>(() => Plan(gameData, new PlanRequest(Game.Dqm4, 0, 0, [], [], long.MaxValue)));

            // A synthesis that lacks an ingredient cannot be applied, and trying leaves the inventory alone.
            Dictionary<int, int> inventory = new() { [1] = 1 };
            Assert.IsNull(ApplyStep(inventory, new PlanStep(StepKind.Synthesize, 5, [1, 1], 0)));
            Assert.HasCount(1, inventory);
            Dictionary<int, int>? made = ApplyStep(new Dictionary<int, int> { [1] = 2, [2] = 1 }, new PlanStep(StepKind.Synthesize, 5, [1, 1], 0));
            Assert.IsNotNull(made);
            CollectionAssert.AreEquivalent(new Dictionary<int, int> { [2] = 1, [5] = 1 }, made);
        }
    }
}
