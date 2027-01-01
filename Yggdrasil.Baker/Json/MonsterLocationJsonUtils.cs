using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class MonsterLocationJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "MonsterLocation");

        /// <summary>
        /// A row of MonsterLocation.json: a Monster appears at a location, under some conditions.
        /// DQM3 has a season and a weather per row, DQM4 a time of day and an environment. The columns that a game does not have are null.
        /// </summary>
        /// <param name="MonsterLocationId"></param>
        /// <param name="MonsterId">A MonsterJson.MonsterId.</param>
        /// <param name="LocationId">A LocationJson.LocationId.</param>
        /// <param name="SeasonId">DQM3: a SeasonJson.SeasonId.</param>
        /// <param name="WeatherId">DQM3: a WeatherJson.WeatherId.</param>
        /// <param name="TimeOfDayId">DQM4: a TimeOfDayJson.TimeOfDayId.</param>
        /// <param name="EnvironmentId">DQM4: an EnvironmentJson.EnvironmentId.</param>
        /// <param name="IsMiniBoss">True if the Monster appears here as a mini boss.</param>
        /// <param name="Chance">DQM4: how likely the Monster is to appear, in percent.</param>
        public sealed record MonsterLocationJson(
            int MonsterLocationId,
            int MonsterId,
            int LocationId,
            int? SeasonId,
            int? WeatherId,
            int? TimeOfDayId,
            int? EnvironmentId,
            bool IsMiniBoss,
            double? Chance);

        public static List<MonsterLocationJson> GetMonsterLocationsJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListMonsterLocationJson);
    }
}
