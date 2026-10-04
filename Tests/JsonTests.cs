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
            (var binary, var quad) = syntheses.GetSplitSynths();
            Assert.AreEqual(714, binary.Count + quad.Count);
        }
    }
}
