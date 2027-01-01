using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class EggTypeJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "EggType");

        /// <summary>
        /// A row of EggType.json: a grade of egg, e.g. Gold. The Name is what EggGradeUnlock.json refers to. Only DQM3 has eggs.
        /// </summary>
        public sealed record EggTypeJson(int EggTypeId, string Name);

        public static List<EggTypeJson> GetEggTypesJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListEggTypeJson);
    }
}
