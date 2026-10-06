using Yggdrasil.Json;
using Yggdrasil.Main;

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
    }
}
