using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Yggdrasil.Json
{
    public static class MonsterLocationsJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.computed.MonsterLocations.json";
        public sealed record LocationJson(
            [property: JsonPropertyName("location")] string Location,
            [property: JsonPropertyName("location_identifier")] string LocationIdentifier,
            [property: JsonPropertyName("seasons")] List<string> Seasons,
            [property: JsonPropertyName("weathers")] List<string> Weathers,
            [property: JsonPropertyName("mini_boss")] bool MiniBoss);
        public sealed record MonsterLocationJson(
            [property: JsonPropertyName("monster_id")] int MonsterId,
            [property: JsonPropertyName("monster")] string Monster,
            [property: JsonPropertyName("monster_identifier")] string MonsterIdentifier,
            [property: JsonPropertyName("locations")] List<LocationJson> Locations);
        public static List<MonsterLocationJson> GetMonsterLocationsJson() => JsonUtils.GetJsonObject<List<MonsterLocationJson>>(ResourcePath) ?? [];
    }
}
