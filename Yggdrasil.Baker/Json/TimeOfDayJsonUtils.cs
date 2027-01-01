using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class TimeOfDayJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "TimeOfDay");

        /// <summary>
        /// A row of TimeOfDay.json: day or night, in DQM4. A Monster only appears at a location at some times.
        /// </summary>
        public sealed record TimeOfDayJson(int TimeOfDayId, string Name);

        public static List<TimeOfDayJson> GetTimesOfDayJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListTimeOfDayJson);
    }
}
