using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class MonsterJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "Monster");

        /// <summary>
        /// A row of Monster.json. Only the columns that are used are read; the file also has stats, trivia and translated names.
        /// A row without a Number is not a Monster but a placeholder that recipes use for "any Monster of this family and rank",
        /// e.g. "Dragon Family (D)".
        /// </summary>
        /// <param name="MonsterId">The key that the other tables refer to. Not the same as Number.</param>
        /// <param name="FamilyId">See FamilyType.</param>
        /// <param name="RankId">See RankType.</param>
        /// <param name="Number">The Monster's number in the game's own list, starting at 1. Null for a placeholder.</param>
        /// <param name="Name"></param>
        /// <param name="Identifier">Lower case name with dashes. The sprite of the Monster is [Identifier]-thumb.png.</param>
        /// <param name="EggTypeId">The kind of egg that the Monster can hatch from, if any. Only DQM3 has eggs.</param>
        public sealed record MonsterJson(
            int MonsterId,
            int FamilyId,
            int RankId,
            int? Number,
            string Name,
            string Identifier,
            int? EggTypeId);

        public static List<MonsterJson> GetMonstersJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListMonsterJson);
    }
}
