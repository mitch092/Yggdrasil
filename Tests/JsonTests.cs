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
            var syntheses = SynthesesUtils.GetSyntheses();
            Assert.HasCount(714, syntheses);
            (var binary, var quad) = syntheses.SplitSynths();
            Assert.AreEqual(714, binary.Count + quad.Count);
        }

        [TestMethod]
        public void TestDeserializeFamilies()
        {
            Assert.HasCount(8, FamilyUtils.GetFamilies());
        }
    }
}
