using System.Collections.Generic;

namespace Yggdrasil.Json
{
    public static class RankJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.raw.Rank.json";
        public sealed record RankJson(int RankId, string Name, string Identifier);
        public static List<RankJson> GetRanksJson() => JsonUtils.GetJsonObject<List<RankJson>>(ResourcePath) ?? [];
    }
}
