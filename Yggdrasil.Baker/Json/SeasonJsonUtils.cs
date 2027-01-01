using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class SeasonJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "Season");

        /// <summary>
        /// A row of Season.json: one of the seasons of DQM3. A Monster only appears at a location in some of them.
        /// </summary>
        public sealed record SeasonJson(int SeasonId, string Name);

        public static List<SeasonJson> GetSeasonsJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListSeasonJson);
    }
}
