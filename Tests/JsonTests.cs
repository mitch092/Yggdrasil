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
    }
}
