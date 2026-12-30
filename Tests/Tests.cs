using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using Yggdrasil.Json;
using Yggdrasil.Main;
using static Yggdrasil.Json.SynthesesJsonUtils;
using static Yggdrasil.Main.GameDataUtils;
using static Yggdrasil.Main.SolverUtils;

namespace Tests
{
    [TestClass]
    public sealed class Tests
    {
        [TestMethod]
        public void TestDeserializeMonsterLocations()
        {
            Assert.HasCount(213, MonsterLocationsJsonUtils.GetMonsterLocationsJson());
        }

        [TestMethod]
        public void TestDeserializeSyntheses()
        {
            Assert.HasCount(714, SynthesesJsonUtils.GetSynths());
        }

        [TestMethod]
        public void TestDeserializeRanks()
        {
            Assert.HasCount(606, MonsterJsonUtils.GetMonstersJson());
        }

        [TestMethod]
        public void TestDeserializeLocationProgression()
        {
            Assert.HasCount(35, LocationProgressionJsonUtils.GetLocationProgressionsJson());
        }

        [TestMethod]
        public void TestCreateMonsters()
        {
            Assert.HasCount(526, MonsterJsonUtils.GetMonstersJson().CreateMonsters());
        }

        [TestMethod]
        public void TestDeserializeEggTypes()
        {
            Assert.HasCount(5, EggTypeJsonUtils.GetEggTypesJson());
        }

        [TestMethod]
        public void TestDeserializeEggGradeUnlock()
        {
            Assert.HasCount(5, EggGradeUnlockJsonUtils.GetEggGradeUnlocksJson());
        }

        [TestMethod]
        public void TestFamilyRankRegex()
        {
            Match match = FamilyRankRegex().Match("Dragon Family (D)");
            Assert.IsTrue(match.Success);
            Assert.AreEqual("Dragon", match.Groups[1].Value);
            Assert.AreEqual("D", match.Groups[2].Value);
        }

        [TestMethod]
        public void TestFamilyRankRegex2()
        {
            Match match = FamilyRankRegex().Match("??? Family (Any)");
            Assert.IsTrue(match.Success);
            Assert.AreEqual("???", match.Groups[1].Value);
            Assert.AreEqual("Any", match.Groups[2].Value);
        }

        [TestMethod]
        public void TestGetFamilyRank()
        {
            int count = 0;

            foreach (SynthesisJson synthesisJson in SynthesesJsonUtils.GetSynths())
            {
                if (synthesisJson is ParentSynthesisJson parentSynthesisJson)
                {
                    if (GameDataUtils.GetFamilyRank(parentSynthesisJson.Parent1) != null)
                    {
                        count++;
                    }
                    if (GameDataUtils.GetFamilyRank(parentSynthesisJson.Parent2) != null)
                    {
                        count++;
                    }
                }
            }

            Assert.AreEqual(539, count);
        }

        [TestMethod]
        public void TestGetGameData()
        {
            GameData gamedata = GameDataUtils.GetGameData();
            Assert.HasCount(526, gamedata.MonsterIdToMonster);
            Assert.HasCount(526, gamedata.MonsterNameToMonster);
            Assert.HasCount(144821, gamedata.SynthIdToSynth);
            Assert.HasCount(526, gamedata.ResultMonsterIdToSynths);
            Assert.HasCount(526, gamedata.IngredientMonsterIdToSynths);
            Assert.HasCount(526, gamedata.ResultMonsterIdToAllIngredients);
            Assert.HasCount(526, gamedata.ResultMonsterIdToAllAncestors);
            Assert.HasCount(35, gamedata.LocationProgressIdtoScoutableMonsters);
            Assert.HasCount(213, gamedata.LocationProgressIdtoScoutableMonsters.Last());
            Assert.HasCount(35, gamedata.LocationProgressIdToEggOnlyMonsters);
            Assert.HasCount(19, gamedata.LocationProgressIdToEggOnlyMonsters.Last());
            Assert.HasCount(1, gamedata.SpeciallyObtainedMonsters);
        }

        [TestMethod]
        public void TestGetDuplicates()
        {
            GameData gamedata = GameDataUtils.GetGameData();
            Monster kingSlime = gamedata.MonsterNameToMonster["King Slime"];
            Synthesis synth = gamedata.ResultMonsterIdToSynths[kingSlime.ID].First();
            Dictionary<Monster, int> kingSlimeIngredients = synth.IngredientCounts();
            Assert.HasCount(1, kingSlimeIngredients);
            Assert.AreEqual(gamedata.MonsterNameToMonster["Behemoth Slime"], kingSlimeIngredients.First().Key);
            Assert.AreEqual(2, kingSlimeIngredients.First().Value);
        }

        [TestMethod]
        public void TestReverseSearch()
        {
            GameData gamedata = GameDataUtils.GetGameData();
            HashSet<Monster> resultSet = gamedata.SpecialIngredientMonsterIdToResultMonsters[gamedata.MonsterNameToMonster["Behemoth Slime"].ID];
            Assert.HasCount(3, resultSet);
            Assert.Contains(gamedata.MonsterNameToMonster["King Slime"], resultSet);
            Assert.Contains(gamedata.MonsterNameToMonster["King Bubble Slime"], resultSet);
            Assert.Contains(gamedata.MonsterNameToMonster["Beshemoth Slime"], resultSet);
        }

        [TestMethod]
        public void TestSolverShellSlime()
        {
            GameData gameData = GameDataUtils.GetGameData();
            List<GameAction> gameActions = SolverUtils.Solve(gameData, [], gameData.MonsterNameToMonster["Shell Slime"], 0).ToList();
            Assert.HasCount(3, gameActions);
        }

        //[TestMethod]
        //public void TestSolverBehemothSlime()
        //{
        //    GameData gameData = GameDataUtils.GetGameData();
        //    List<GameAction> gameActions = SolverUtils.Solve(gameData, [], gameData.MonsterNameToMonster["Behemoth Slime"], 0).ToList();
        //    Assert.HasCount(5, gameActions);
        //}

        //[TestMethod]
        //public void TestSolverBubbleSlime()
        //{
        //    GameData gameData = GameDataUtils.GetGameData();
        //    List<GameAction> gameActions = SolverUtils.Solve(gameData, [], gameData.MonsterNameToMonster["Bubble Slime"], 0).ToList();
        //    Assert.HasCount(7, gameActions);
        //}

        [TestMethod]
        public void TestSolverKingSlime()
        {
            GameData gameData = GameDataUtils.GetGameData();
            var dict = new Dictionary<Monster, int>();
            dict[gameData.MonsterNameToMonster["Behemoth Slime"]] = 1;
            List<GameAction> gameActions = SolverUtils.Solve(gameData, dict, gameData.MonsterNameToMonster["King Slime"], 0).ToList();
            Assert.HasCount(6, gameActions);
        }

        [TestMethod]
        public void TestSolverCorvus()
        {
            Stopwatch watch = Stopwatch.StartNew();
            GameData gameData = GameDataUtils.GetGameData();
            List<GameAction> gameActions = SolverUtils.Solve(gameData, [], gameData.MonsterNameToMonster["Corvus"], 2).ToList();
            TimeSpan time = watch.Elapsed;
            Assert.IsNotEmpty(gameActions);
        }

        //[TestMethod]
        //public void TestSolver()
        //{
        //    Core.GameData gameData = Core.GetGameData();
        //    Dictionary<string, int> nameInventory = [];
        //    var gameActions = Core.Solve(Core.GetGameData(), [], gameData.MonstersByName["Bubble Slime"], 0);
        //    Assert.IsNotEmpty(gameActions);
        //}
    }
}
