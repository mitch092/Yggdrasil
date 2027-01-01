using System.Collections.Generic;
using System.Text.Json.Serialization;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class EggGradeUnlockJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "reference", "EggGradeUnlock");

        /// <summary>
        /// A row of EggGradeUnlock.json, which is maintained by hand: eggs of this grade can be found once this location is unlocked.
        /// </summary>
        public sealed record EggGradeUnlockJson(
           [property: JsonPropertyName("grade")] string Grade,
           [property: JsonPropertyName("unlock_location")] string UnlockLocation);

        public static List<EggGradeUnlockJson> GetEggGradeUnlocksJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListEggGradeUnlockJson);
    }
}
