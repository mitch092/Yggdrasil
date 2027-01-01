using System.Collections.Generic;
using System.Text.Json.Serialization;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class HardToScoutJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "reference", "HardToScout");

        /// <summary>
        /// A row of HardToScout.json, which is maintained by hand: a Monster that can be scouted, but that a player would much rather not have to scout.
        /// Those are the metal slimes: they are rare, and they run away.
        /// </summary>
        /// <param name="Monster">The MonsterJson.Name of the Monster.</param>
        public sealed record HardToScoutJson(
            [property: JsonPropertyName("monster")] string Monster);

        public static List<HardToScoutJson> GetHardToScoutJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListHardToScoutJson);
    }
}
