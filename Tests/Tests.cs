using System;
using System.Collections.Generic;
using System.Linq;
using Yggdrasil.Baker.Json;
using Yggdrasil.Baker.Rules;
using Yggdrasil.Games;
using Yggdrasil.Main;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.PlannerUtils;
using static Yggdrasil.Main.SolverIndexUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Tests
{
    /// <summary>
    /// The data files and what is made of them. Most of these are exact counts, per game:
    /// they are expected to change when the json data or the rules of the Baker (GameDataBuilder and SolverIndexBuilder) change, and then have to be derived again on purpose.
    ///
    /// The games that are tested are the ones that the program has: the code that the Baker wrote when the solution was built (BakedGames).
    /// TestBakedGamesAreWhatTheRulesMake is what ties that code to the data files and the rules.
    /// </summary>
    [TestClass]
    public sealed class Tests
    {
        private static readonly Lazy<GameData> s_dqm3 = new(() => BakedGames.GetGameData(Game.Dqm3));
        private static readonly Lazy<GameData> s_dqm4 = new(() => BakedGames.GetGameData(Game.Dqm4));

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
        /// The Monsters that are hard to scout are the three metal slimes, in both games. Each has to be a Monster of the game that can be scouted somewhere, or its row would do nothing.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3)]
        [DataRow(Game.Dqm4)]
        public void TestHardToScout(Game game)
        {
            GameData gameData = GetData(game);
            List<string> names = HardToScoutJsonUtils.GetHardToScoutJson(game).Select(row => row.Monster).ToList();
            Assert.AreEqual("Metal Slime | Liquid Metal Slime | Metal King Slime", string.Join(" | ", names));
            foreach (string name in names)
            {
                Monster monster = gameData.MonsterNameToMonster[name];
                Assert.IsTrue(gameData.MonsterIdToIsHardToScout[monster.ID], name);
                Assert.IsNotEmpty(gameData.MonsterIdToScoutSpots[monster.ID], name);
                Assert.IsTrue(gameData.IsHardAcquisition(monster, AcquireType.Scout), name);
            }
            Assert.AreEqual(names.Count, gameData.MonsterIdToIsHardToScout.Count(isHard => isHard));
            Monster slime = gameData.MonsterNameToMonster["Slime"];
            Assert.IsFalse(gameData.IsHardAcquisition(slime, AcquireType.Scout));
            Assert.IsTrue(gameData.IsHardAcquisition(slime, AcquireType.Egg));
            Assert.IsTrue(gameData.IsHardAcquisition(slime, AcquireType.Special));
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
        [DataRow(Game.Dqm3, 526, 714, 135618, 35)]
        [DataRow(Game.Dqm4, 580, 850, 172814, 38)]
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

        private static void AssertSame<T>(T[] expected, T[] actual, string what)
            where T : IEquatable<T>
        {
            if (!expected.AsSpan().SequenceEqual(actual))
            {
                int length = Math.Min(expected.Length, actual.Length);
                int first = 0;
                while (first < length && expected[first].Equals(actual[first]))
                {
                    first++;
                }
                Assert.Fail($"{what}: {expected.Length} values by the rules and {actual.Length} baked, and they differ at {first}"
                    + (first < length ? $" ({expected[first]} by the rules, {actual[first]} baked)." : "."));
            }
        }

        /// <summary>
        /// A game that the program has is the code that the Baker wrote when the solution was built (Yggdrasil.Games). This makes the same game again, here and now,
        /// out of the data files and by the rules, and the two have to be the same in everything: the catalog, every array of the SolverIndex (also the ones that
        /// the index arranges itself), and every table of every progress level.
        ///
        /// So what is written down is all there is to a game, the code that writes it loses nothing, and the build has run the Baker that the solution has now.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3)]
        [DataRow(Game.Dqm4)]
        public void TestBakedGamesAreWhatTheRulesMake(Game game)
        {
            GameData baked = BakedGames.GetGameData(game);
            GameData built = GameDataBuilder.Build(game);
            Assert.AreSame(baked, BakedGames.GetGameData(game));
            Assert.AreNotSame(baked, built);
            Assert.AreEqual(game, baked.Game);

            // The catalog. Records are compared by what they hold, lists inside records one by one.
            CollectionAssert.AreEqual(built.MonsterIdToMonster, baked.MonsterIdToMonster);
            CollectionAssert.AreEqual(built.Locations, baked.Locations);
            CollectionAssert.AreEqual(built.MonsterIdToEggSource, baked.MonsterIdToEggSource);
            AssertSame(built.MonsterIdToIsHardToScout, baked.MonsterIdToIsHardToScout, "hard to scout");
            CollectionAssert.AreEqual(built.MonsterNameToMonster.OrderBy(entry => entry.Key, StringComparer.Ordinal).ToList(), baked.MonsterNameToMonster.OrderBy(entry => entry.Key, StringComparer.Ordinal).ToList());

            Assert.HasCount(built.ConditionAxes.Length, baked.ConditionAxes);
            for (int axisId = 0; axisId < built.ConditionAxes.Length; axisId++)
            {
                Assert.AreEqual(built.ConditionAxes[axisId].Name, baked.ConditionAxes[axisId].Name);
                Assert.AreEqual(built.ConditionAxes[axisId].Unremarkable, baked.ConditionAxes[axisId].Unremarkable);
                CollectionAssert.AreEqual(built.ConditionAxes[axisId].Values.ToList(), baked.ConditionAxes[axisId].Values.ToList());
            }

            Assert.HasCount(built.MonsterIdToScoutSpots.Length, baked.MonsterIdToScoutSpots);
            int spots = 0;
            for (int monsterId = 0; monsterId < built.MonsterIdToScoutSpots.Length; monsterId++)
            {
                ScoutSpot[] builtSpots = built.MonsterIdToScoutSpots[monsterId];
                ScoutSpot[] bakedSpots = baked.MonsterIdToScoutSpots[monsterId];
                Assert.HasCount(builtSpots.Length, bakedSpots, built.MonsterIdToMonster[monsterId].Name);
                for (int i = 0; i < builtSpots.Length; i++)
                {
                    Assert.AreEqual(builtSpots[i].Location, bakedSpots[i].Location);
                    // A location of a spot is one of the game's, not a copy of it.
                    Assert.AreSame(baked.Locations[bakedSpots[i].Location.ProgressLevel], bakedSpots[i].Location);
                    Assert.AreEqual(builtSpots[i].IsMiniBoss, bakedSpots[i].IsMiniBoss);
                    Assert.AreEqual(builtSpots[i].Chance, bakedSpots[i].Chance);
                    CollectionAssert.AreEqual(builtSpots[i].ConditionMasks.ToList(), bakedSpots[i].ConditionMasks.ToList());
                    spots++;
                }
            }
            Assert.IsGreaterThan(200, spots);

            Assert.HasCount(built.Recipes.Length, baked.Recipes);
            for (int recipeId = 0; recipeId < built.Recipes.Length; recipeId++)
            {
                Recipe builtRecipe = built.Recipes[recipeId];
                Recipe bakedRecipe = baked.Recipes[recipeId];
                Assert.AreEqual(builtRecipe.ID, bakedRecipe.ID);
                Assert.AreEqual(builtRecipe.Result, bakedRecipe.Result);
                Assert.AreSame(baked.MonsterIdToMonster[bakedRecipe.Result.ID], bakedRecipe.Result);
                Assert.AreEqual(builtRecipe.MinPlusTotal, bakedRecipe.MinPlusTotal);
                CollectionAssert.AreEqual(builtRecipe.Ingredients.ToList(), bakedRecipe.Ingredients.ToList());
            }
            for (int monsterId = 0; monsterId < built.MonsterIdToMonster.Length; monsterId++)
            {
                CollectionAssert.AreEqual(built.ResultMonsterIdToRecipes[monsterId].Select(recipe => recipe.ID).ToList(), baked.ResultMonsterIdToRecipes[monsterId].Select(recipe => recipe.ID).ToList());
                CollectionAssert.AreEqual(built.SpecialIngredientMonsterIdToRecipes[monsterId].Select(recipe => recipe.ID).ToList(), baked.SpecialIngredientMonsterIdToRecipes[monsterId].Select(recipe => recipe.ID).ToList());
            }

            // The SolverIndex: every array of it.
            SolverIndex builtIndex = built.SolverIndex;
            SolverIndex bakedIndex = baked.SolverIndex;
            Assert.AreEqual(builtIndex.MonsterCount, bakedIndex.MonsterCount);
            AssertSame(builtIndex.SynthResults, bakedIndex.SynthResults, "SynthResults");
            AssertSame(builtIndex.SynthIngredientStarts, bakedIndex.SynthIngredientStarts, "SynthIngredientStarts");
            AssertSame(builtIndex.SynthIngredients, bakedIndex.SynthIngredients, "SynthIngredients");
            AssertSame(builtIndex.SynthSpecialFlags, bakedIndex.SynthSpecialFlags, "SynthSpecialFlags");
            AssertSame(builtIndex.UsedInStarts, bakedIndex.UsedInStarts, "UsedInStarts");
            AssertSame(builtIndex.UsedIn, bakedIndex.UsedIn, "UsedIn");
            AssertSame(builtIndex.UsedInGroupStarts, bakedIndex.UsedInGroupStarts, "UsedInGroupStarts");
            AssertSame(builtIndex.UsedInGroupResults, bakedIndex.UsedInGroupResults, "UsedInGroupResults");
            AssertSame(builtIndex.UsedInGroupEnds, bakedIndex.UsedInGroupEnds, "UsedInGroupEnds");
            AssertSame(builtIndex.ProducedByStarts, bakedIndex.ProducedByStarts, "ProducedByStarts");
            AssertSame(builtIndex.ProducedBy, bakedIndex.ProducedBy, "ProducedBy");
            AssertSame(builtIndex.IsHardToScout, bakedIndex.IsHardToScout, "IsHardToScout");
            AssertSame(builtIndex.Hardness, bakedIndex.Hardness, "Hardness");
            CollectionAssert.AreEqual(builtIndex.SynthMinPlusTotals.OrderBy(entry => entry.Key).ToList(), bakedIndex.SynthMinPlusTotals.OrderBy(entry => entry.Key).ToList());
            // The index uses the game's own table of what is hard to scout, as the rules do.
            Assert.AreSame(baked.MonsterIdToIsHardToScout, bakedIndex.IsHardToScout);

            // The tables of every progress level.
            Assert.HasCount(builtIndex.AcquireKinds.Length, bakedIndex.AcquireKinds);
            Assert.AreEqual(builtIndex.ScratchCosts.Length, bakedIndex.ScratchCosts.Length);
            Assert.AreEqual(builtIndex.ScratchSynths.Length, bakedIndex.ScratchSynths.Length);
            for (int level = 0; level < builtIndex.AcquireKinds.Length; level++)
            {
                AssertSame(builtIndex.AcquireKinds[level], bakedIndex.AcquireKinds[level], $"AcquireKinds of level {level}");
                AssertSame(builtIndex.ScratchCosts[level], bakedIndex.ScratchCosts[level], $"ScratchCosts of level {level}");
                AssertSame(builtIndex.ScratchSynths[level], bakedIndex.ScratchSynths[level], $"ScratchSynths of level {level}");
                AssertSame(builtIndex.GetPartnerLimits(level), bakedIndex.GetPartnerLimits(level), $"partner limits of level {level}");
            }
        }

        /// <summary>
        /// Every game that there is has its data in the program.
        /// </summary>
        [TestMethod]
        public void TestEveryGameIsBaked()
        {
            Assert.IsNotEmpty(GameUtils.AllGames);
            CollectionAssert.AreEquivalent(Enum.GetValues<Game>(), GameUtils.AllGames);
            foreach (Game game in GameUtils.AllGames)
            {
                Assert.AreEqual(game, BakedGames.GetGameData(game).Game);
            }
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => BakedGames.GetGameData((Game)99));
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
        /// The hard Monsters: the ones that cannot be made out of nothing without a hard acquisition (scouting a metal slime, hatching an egg-only Monster, obtaining a Monster by special means),
        /// however far the player has come. The hardness of a Monster is how many of those it takes at the least.
        /// The Monsters that the player named as examples of hard ones are hard, and what they are made from besides is not.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, 65, 5, "Metal Slime=1 | Liquid Metal Slime=1 | Metal King Slime=1 | Gem slime=1 | Emperor Slime=1 | Grandpa Slime=2 | Fuzzy=1 | Ethereal Serpent=1 | Estark=5 | King Slime=0 | Slime=0 | Balhib=0")]
        [DataRow(Game.Dqm4, 39, 9, "Metal Slime=1 | Liquid Metal Slime=1 | Metal King Slime=1 | Gem Slime=1 | Emperor Slime=1 | Grandpa Slime=2 | Family Knight=1 | Lucifus, Eagle of Death=9 | King Slime=0 | Slime=0 | Balhib=0")]
        public void TestHardness(Game game, int hardMonsters, int highest, string examples)
        {
            GameData gameData = GetData(game);
            int[] hardness = gameData.SolverIndex.Hardness;
            CollectionAssert.AreEqual(HardMonsters.ComputeHardness(gameData, HardMonsters.GetSyntheses(gameData.SolverIndex)), hardness);
            Assert.AreEqual(hardMonsters, hardness.Count(value => value > 0));
            Assert.AreEqual(highest, hardness.Max());
            IEnumerable<string> names = examples.Split(" | ").Select(example => example[..example.LastIndexOf('=')]);
            Assert.AreEqual(examples, string.Join(" | ", names.Select(name => $"{name}={hardness[gameData.MonsterNameToMonster[name].ID]}")));

            // A Monster that is acquired by a hard acquisition, and cannot be made in any other way, has a hardness of exactly 1. One that is scouted like any other has none.
            int lastLevel = gameData.Locations.Length - 1;
            SolverIndex index = gameData.SolverIndex;
            foreach (Monster monster in gameData.MonsterIdToMonster)
            {
                if (gameData.GetAcquireType(monster, lastLevel) is AcquireType acquireType)
                {
                    bool isHard = gameData.IsHardAcquisition(monster, acquireType);
                    Assert.AreEqual(isHard, index.IsHardAcquisition(lastLevel, monster.ID), monster.Name);
                    Assert.AreEqual(isHard ? 1 : 0, hardness[monster.ID], monster.Name);
                }
                else
                {
                    Assert.IsFalse(index.IsHardAcquisition(lastLevel, monster.ID), monster.Name);
                }
            }
            // No Synthesis makes a Monster that is harder than its ingredients are together.
            foreach ((int result, int[] ingredients) in HardMonsters.GetSyntheses(index))
            {
                Assert.IsLessThanOrEqualTo(ingredients.Sum(ingredient => hardness[ingredient]), hardness[result]);
            }
        }

        /// <summary>
        /// The Syntheses that take hard Monsters without needing to are dropped when the SolverIndex is made (SolverIndexBuilder.Build), and that is all there is to keeping hard Monsters
        /// out of plans: the Solver looks for the shortest plan in what is left. This is the check that dropping them is enough, and that nothing is lost by it. Per game:
        /// - What is left is what the rule says: per result, the Syntheses whose ingredients are the least hard together. No Monster is harder to make than it was.
        /// - What the player asked for: a Synthesis only has a hard ingredient if every Synthesis of its result has one. In the data of the games, those are all Syntheses that make
        ///   a hard Monster, and there are only a few dozen of them. So the plan for a Monster that is not hard has no hard Monster anywhere in it, whatever the player owns and however far they are.
        /// - At every progress level, with nothing owned: a Monster that could be made can still be made, and EVERY shortest plan that is left for it has the fewest hard acquisitions
        ///   that any plan had before, and is as short as the shortest plan with that few. So whichever shortest plan the Solver returns, it is a plan that avoids hard acquisitions at any price.
        /// The last one is a fact about the data of the games, like the counts in the other tests, and not something that the rule promises. If new data breaks it, the rule has to be looked at again.
        /// The numbers are how many Syntheses are dropped, how many of the ones that are left have a hard ingredient, and the most hard acquisitions that any Monster takes at any progress level.
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, 21394, 45, 10)]
        [DataRow(Game.Dqm4, 9432, 32, 36)]
        public void TestHardSynthesesAreNotNeeded(Game game, int dropped, int withHardIngredients, int mostHardAcquisitions)
        {
            GameData gameData = GetData(game);
            SolverIndex index = gameData.SolverIndex;
            List<(int Result, int[] Ingredients)> before = HardMonsters.AssertSynthesesDropped(gameData, game.ToString());
            List<(int Result, int[] Ingredients)> left = HardMonsters.GetSyntheses(index);
            Assert.AreEqual(dropped, before.Count - left.Count);

            int[] hardness = index.Hardness;
            HashSet<int> madeWithoutHard = left.Where(synthesis => synthesis.Ingredients.All(ingredient => hardness[ingredient] == 0)).Select(synthesis => synthesis.Result).ToHashSet();
            int withHard = 0;
            foreach ((int result, int[] ingredients) in left)
            {
                if (ingredients.Any(ingredient => hardness[ingredient] > 0))
                {
                    withHard++;
                    Assert.DoesNotContain(result, madeWithoutHard);
                    Assert.IsGreaterThan(0, hardness[result]);
                }
            }
            Assert.AreEqual(withHardIngredients, withHard);

            int hardest = 0;
            for (int level = 0; level < gameData.Locations.Length; level++)
            {
                (int Hard, int Actions)?[] best = HardMonsters.FromScratch(gameData, before, level);
                (int Hard, int Actions)?[] worstOfShortest = HardMonsters.FromScratch(gameData, left, level, shortestFirst: true);
                int[] scratchCosts = index.ScratchCosts[level];
                foreach (Monster monster in gameData.MonsterIdToMonster)
                {
                    Assert.AreEqual(best[monster.ID], worstOfShortest[monster.ID], $"{monster.Name} at level {level}");
                    Assert.AreEqual(best[monster.ID]?.Actions ?? Unobtainable, scratchCosts[monster.ID], $"{monster.Name} at level {level}");
                    hardest = Math.Max(hardest, best[monster.ID]?.Hard ?? 0);
                }
            }
            Assert.AreEqual(mostHardAcquisitions, hardest);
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
            // A hard Monster is left out as an ingredient, because Harmour can be made without one. Of the Material family those are the ones that only hatch from eggs.
            int[] hardness = index.Hardness;
            int lastLevel = gamedata.Locations.Length - 1;
            List<Monster> fits = gamedata.MonsterIdToMonster.Where(monster => monster.Family == FamilyType.Material && monster.Rank <= phantomFencer.Rank && monster.Name != "Harmour").ToList();
            int expected = fits.Count(monster => hardness[monster.ID] == 0);
            Assert.HasCount(expected, withFencer);
            Assert.IsGreaterThan(1, expected);
            Assert.IsLessThan(fits.Count, expected);
            Assert.IsTrue(fits.Where(monster => hardness[monster.ID] > 0).All(monster => gamedata.GetAcquireType(monster, lastLevel) == AcquireType.Egg));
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
            // Nine Metal King Slimes go into it, and there is no way around any of them.
            Assert.AreEqual(9, HardMonsters.CountHardAcquisitions(gameData, solution.Actions));
            Assert.AreEqual(new AcquireAction(gameData.MonsterNameToMonster["Slime"], AcquireType.Scout), SolverUtils.Solve(gameData, [], gameData.MonsterNameToMonster["Slime"], 0).Single());
        }

        /// <summary>
        /// A plan as the web app gets it: json in, json out. Doing its steps one by one must end with the target in the inventory,
        /// and after every step the plan for what is left must be exactly one step shorter.
        /// The web app passes that length along when it asks for the plan after a step, which must not change the answer.
        /// The second and third rows are plans with hard acquisitions in them, which the web app marks (PlannerUtils.IsHardAcquisition).
        /// </summary>
        [TestMethod]
        [DataRow(Game.Dqm3, "King Slime", 3, 0)]
        [DataRow(Game.Dqm3, "Nokturnus", 34, 4)]
        [DataRow(Game.Dqm3, "Grandpa Slime", 34, 2)]
        [DataRow(Game.Dqm4, "King Slime", 4, 0)]
        public void TestPlanStepByStep(Game game, string targetName, int progressLevel, int hardAcquisitions)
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
            // The steps that the web app marks as hard to get: the same ones that are hard acquisitions as actions.
            Assert.AreEqual(hardAcquisitions, plan.Steps.Count(step => IsHardAcquisition(gameData, step)));
            Assert.AreEqual(hardAcquisitions, plan.Steps.Count(step => step.Kind is StepKind.Egg or StepKind.Special || (step.Kind == StepKind.Scout && gameData.MonsterIdToIsHardToScout[step.MonsterId])));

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
