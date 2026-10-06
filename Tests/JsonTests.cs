using Yggdrasil.Json;

namespace Tests
{
    [TestClass]
    public sealed class JsonTests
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
        public void TestDeserializeFamilies()
        {
            Assert.HasCount(8, FamilyJsonUtils.GetFamiliesJson());
        }

        [TestMethod]
        public void TestDeserializeRanks()
        {
            Assert.HasCount(606, MonsterJsonUtils.GetMonstersJson());
        }

        [TestMethod]
        public void TestDeserializeMonsters()
        {
            Assert.HasCount(10, RankJsonUtils.GetRanksJson());
        }

        [TestMethod]
        public void TestDeserializeLocationProgression()
        {
            Assert.HasCount(35, LocationProgressionJsonUtils.GetLocationProgressionsJson());
        }
    }
}
