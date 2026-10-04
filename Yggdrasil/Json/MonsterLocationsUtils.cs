using System;
using System.Collections.Generic;
using System.Text;

namespace Yggdrasil.Json
{
    public static class MonsterLocationsUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.computed.MonsterLocations.json";
        public sealed record Location(string location, string location_identifier, List<string> seasons, List<string> weathers, bool mini_boss);
        public sealed record MonsterLocation(int monster_id, string monster, string monster_identifier, List<Location> locations);
        public static readonly List<MonsterLocation> MonsterLocations = JsonUtils.GetJsonObject<List<MonsterLocation>>(ResourcePath) ?? [];
    }
}
