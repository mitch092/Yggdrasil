using System.Collections.Generic;
using Yggdrasil.Main;
using static Yggdrasil.Json.EggGradeUnlockJsonUtils;
using static Yggdrasil.Json.EggTypeJsonUtils;
using static Yggdrasil.Json.EnvironmentJsonUtils;
using static Yggdrasil.Json.HardToScoutJsonUtils;
using static Yggdrasil.Json.LocationJsonUtils;
using static Yggdrasil.Json.LocationProgressionJsonUtils;
using static Yggdrasil.Json.MonsterJsonUtils;
using static Yggdrasil.Json.MonsterLocationJsonUtils;
using static Yggdrasil.Json.MonsterSynthesisJsonUtils;
using static Yggdrasil.Json.SeasonJsonUtils;
using static Yggdrasil.Json.TimeOfDayJsonUtils;
using static Yggdrasil.Json.WeatherJsonUtils;

namespace Yggdrasil.Json
{
    public static class GameJsonUtils
    {
        /// <summary>
        /// Every table of one game, as read from its data files. This is all that GameDataUtils.GetGameData needs,
        /// so a made up game (the Solver tests use those) is just one of these with made up rows.
        /// A table that the game does not have is an empty list.
        /// </summary>
        public sealed record GameJson(
            List<MonsterJson> Monsters,
            List<MonsterSynthesisJson> MonsterSyntheses,
            List<MonsterLocationJson> MonsterLocations,
            List<LocationJson> Locations,
            List<LocationProgression> LocationProgressions,
            List<SeasonJson> Seasons,
            List<WeatherJson> Weathers,
            List<TimeOfDayJson> TimesOfDay,
            List<EnvironmentJson> Environments,
            List<EggTypeJson> EggTypes,
            List<EggGradeUnlockJson> EggGradeUnlocks,
            List<HardToScoutJson> HardToScout);

        public static GameJson GetGameJson(Game game) => new(
            GetMonstersJson(game),
            GetMonsterSynthesesJson(game),
            GetMonsterLocationsJson(game),
            GetLocationsJson(game),
            GetLocationProgressionsJson(game),
            GetSeasonsJson(game),
            GetWeathersJson(game),
            GetTimesOfDayJson(game),
            GetEnvironmentsJson(game),
            GetEggTypesJson(game),
            GetEggGradeUnlocksJson(game),
            GetHardToScoutJson(game));
    }
}
