using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class MonsterSynthesisJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "MonsterSynthesis");

        /// <summary>
        /// A row of MonsterSynthesis.json: one recipe. Every Monster ID is a MonsterJson.MonsterId, which can be a placeholder for a family and rank.
        /// A recipe has either two parents, or four grandparents (1A and 1B make the first parent, 2A and 2B the second).
        /// </summary>
        /// <param name="MonsterSynthesisId"></param>
        /// <param name="MonsterResultId"></param>
        /// <param name="MonsterParent1Id"></param>
        /// <param name="MonsterParent2Id"></param>
        /// <param name="MonsterGrandParent1AId"></param>
        /// <param name="MonsterGrandParent1BId"></param>
        /// <param name="MonsterGrandParent2AId"></param>
        /// <param name="MonsterGrandParent2BId"></param>
        /// <param name="MinPlusTotal">DQM4 only: the recipe needs the plus values of the two parents to add up to at least this. 0 if the recipe has no such condition.</param>
        public sealed record MonsterSynthesisJson(
            int MonsterSynthesisId,
            int MonsterResultId,
            int? MonsterParent1Id,
            int? MonsterParent2Id,
            int? MonsterGrandParent1AId,
            int? MonsterGrandParent1BId,
            int? MonsterGrandParent2AId,
            int? MonsterGrandParent2BId,
            int MinPlusTotal = 0);

        public static List<MonsterSynthesisJson> GetMonsterSynthesesJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListMonsterSynthesisJson);
    }
}
