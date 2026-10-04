using Yggdrasil.Json;

namespace Tests
{
    [TestClass]
    public sealed class JsonTests
    {
        [TestMethod]
        public void TestDeserializeMonsterLocations()
        {
            Assert.HasCount(213, MonsterLocationsUtils.MonsterLocations);
        }

        [TestMethod]
        public void TestDeserializeSyntheses()
        {
            Assert.HasCount(714, SynthesesUtils.Syntheses);
            Assert.AreEqual(714, SynthesesUtils.BinarySyntheses.Count + SynthesesUtils.QuadSyntheses.Count);
        }
    }
}
