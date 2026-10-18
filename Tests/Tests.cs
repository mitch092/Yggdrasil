using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using Yggdrasil.Json;
using Yggdrasil.Main;
using static Yggdrasil.Json.MonsterJsonUtils;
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
            Assert.HasCount(526, gamedata.MonstersbyId);
            Assert.HasCount(526, gamedata.MonstersByName);
            Assert.HasCount(526, gamedata.SynthsByResult);
            Assert.HasCount(526, gamedata.SynthsByParent);
            Assert.HasCount(526, gamedata.DependenciesByResult);
            Assert.HasCount(526, gamedata.RelevantMonsters);
            Assert.HasCount(526, gamedata.MaxCopies);
            Assert.HasCount(35, gamedata.ScoutableMonsters);
            Assert.HasCount(20, gamedata.EggOnlyMonsters);
        }

        [TestMethod]
        public void TestSolverShellSlime()
        {
            GameData gameData = GameDataUtils.GetGameData();
            List<GameAction> gameActions = SolverUtils.Solve(gameData, new Dictionary<string, int>(), "Shell Slime", 0).ToList();
            Assert.HasCount(3, gameActions);
        }

        [TestMethod]
        public void TestSolverBehemothSlime()
        {
            GameData gameData = GameDataUtils.GetGameData();
            List<GameAction> gameActions = SolverUtils.Solve(gameData, new Dictionary<string, int>(), "Behemoth Slime", 0).ToList();
            Assert.HasCount(5, gameActions);
        }

        [TestMethod]
        public void TestSolverBubbleSlime()
        {
            GameData gameData = GameDataUtils.GetGameData();
            List<GameAction> gameActions = SolverUtils.Solve(gameData, new Dictionary<string, int>(), "Bubble Slime", 0).ToList();
            Assert.HasCount(7, gameActions);
        }

        [TestMethod]
        public void TestSolverKingSlime()
        {
            Stopwatch watch = Stopwatch.StartNew();
            GameData gameData = GameDataUtils.GetGameData();
            List<GameAction> gameActions = SolverUtils.Solve(gameData, new Dictionary<string, int>(), "King Slime", 0).ToList();
            TimeSpan time = watch.Elapsed;
            Assert.HasCount(11, gameActions);
        }

        [TestMethod]
        public void TestSolverCorvus()
        {
            GameData gameData = GameDataUtils.GetGameData();
            List<GameAction> gameActions = SolverUtils.Solve(gameData, new Dictionary<string, int>(), "Corvus", 2).ToList();
            Assert.IsNotEmpty(gameActions);
        }

        [TestMethod]
        public void TestEstimateCost()
        {
            GameData gameData = GameDataUtils.GetGameData();
            Dictionary<string, int> nameInventory = [];
            Inventory inventory = gameData.MonstersByName.FromNames(nameInventory).FromDict();
            Estimator estimator = new(gameData, gameData.MonstersByName["Corvus"], 34);
            int? estimatedActions = estimator.EstimateActions(inventory);
            Assert.AreEqual(45, estimatedActions);
        }

        [TestMethod]
        public void TestGetUnobtainableMonsters()
        {
            GameData gameData = GameDataUtils.GetGameData();
            Dictionary<string, int> nameInventory = [];
            Inventory inventory = gameData.MonstersByName.FromNames(nameInventory).FromDict();
            HashSet<Monster> unobtainable = gameData.GetUnobtainableMonsters(inventory, gameData.MonstersByName["Corvus"], 0);
            Assert.HasCount(1, unobtainable);
        }
    }
}
