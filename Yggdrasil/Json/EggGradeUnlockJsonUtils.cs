using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Yggdrasil.Json
{
    public static class EggGradeUnlockJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.reference.EggGradeUnlock.json";
        public sealed record EggGradeUnlockJson(
           [property: JsonPropertyName("grade")] string Grade,
           [property: JsonPropertyName("unlock_location")] string UnlockLocation);
        public static List<EggGradeUnlockJson> GetEggGradeUnlocksJson() => JsonUtils.GetJsonObject<List<EggGradeUnlockJson>>(ResourcePath) ?? [];
    }
}
