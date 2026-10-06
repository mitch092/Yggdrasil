using System;
using System.Collections.Generic;
using System.Text;

namespace Yggdrasil.Json
{
    public static class MonsterLocationsJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.computed.MonsterLocations.json";
        public sealed record LocationJson(string location, string location_identifier, List<string> seasons, List<string> weathers, bool mini_boss);
        public sealed record MonsterLocationJson(int monster_id, string monster, string monster_identifier, List<LocationJson> locations);
        public static List<MonsterLocationJson> GetMonsterLocationsJson() => JsonUtils.GetJsonObject<List<MonsterLocationJson>>(ResourcePath) ?? [];
    }
}
