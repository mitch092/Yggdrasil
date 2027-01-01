using System.Collections.Generic;
using System.Text.Json.Serialization;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class LocationProgressionJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "reference", "LocationProgression");

        /// <summary>
        /// A row of LocationProgression.json, which is maintained by hand: the order in which the story unlocks the locations.
        /// Only the locations listed here count: a Monster that only appears elsewhere cannot be scouted.
        /// </summary>
        /// <param name="Location">The LocationJson.Name of the location.</param>
        /// <param name="UnlockOrder">Lower is earlier. The position in this order is the progress level that the Solver takes.</param>
        /// <param name="Circle">DQM3: the circle of Nadiria that the location is in, if any.</param>
        /// <param name="Echelon">DQM3: the echelon of that circle.</param>
        /// <param name="Region">DQM4: the region that the location is in.</param>
        public sealed record LocationProgression(
            [property: JsonPropertyName("location")] string Location,
            [property: JsonPropertyName("unlock_order")] int UnlockOrder,
            [property: JsonPropertyName("circle")] string? Circle = null,
            [property: JsonPropertyName("echelon")] string? Echelon = null,
            [property: JsonPropertyName("region")] string? Region = null);

        public static List<LocationProgression> GetLocationProgressionsJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListLocationProgression);
    }
}
