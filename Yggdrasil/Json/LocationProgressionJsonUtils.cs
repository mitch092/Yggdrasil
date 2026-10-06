using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Yggdrasil.Json
{
    public static class LocationProgressionJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.reference.LocationProgression.json";
        public sealed record LocationProgression(
            [property: JsonPropertyName("location")] string Location,
            [property: JsonPropertyName("unlock_order")] int UnlockOrder,
            [property: JsonPropertyName("circle")] string? Circle,
            [property: JsonPropertyName("echelon")] string? Echelon);
        public static List<LocationProgression> GetLocationProgressionsJson() => JsonUtils.GetJsonObject<List<LocationProgression>>(ResourcePath) ?? [];
    }
}
