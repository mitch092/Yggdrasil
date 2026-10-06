using System;
using System.Collections.Generic;
using System.Text;

namespace Yggdrasil.Json
{
    public static class LocationProgressionJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.reference.LocationProgression.json";
        public sealed record LocationProgression(string location, int unlock_order, string? circle, string? echelon);
        public static List<LocationProgression> GetLocationProgressionsJson() => JsonUtils.GetJsonObject<List<LocationProgression>>(ResourcePath) ?? [];
    }
}
