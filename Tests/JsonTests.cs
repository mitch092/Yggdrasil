using Yggdrasil.Json;

namespace Tests
{
    [TestClass]
    public sealed class JsonTests
    {
        [TestMethod]
        public void TestDeserializeMonsterLocations()
        {
            Assert.HasCount(213, MonsterLocationsUtils.GetMonsterLocations());
        }

        [TestMethod]
        public void TestDeserializeSyntheses()
        {
            Assert.HasCount(714, SynthesesUtils.GetSynths());
        }

        [TestMethod]
        public void TestDeserializeFamilies()
        {
            Assert.HasCount(8, FamilyUtils.GetFamilies());
        }
    }
}
