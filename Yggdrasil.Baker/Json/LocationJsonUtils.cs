using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class LocationJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "Location");

        /// <summary>
        /// A row of Location.json. The Name is what LocationProgression.json refers to.
        /// </summary>
        public sealed record LocationJson(int LocationId, string Name, string Identifier);

        public static List<LocationJson> GetLocationsJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListLocationJson);
    }
}
