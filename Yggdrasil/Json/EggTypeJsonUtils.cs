using System.Collections.Generic;

namespace Yggdrasil.Json
{
    public static class EggTypeJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.raw.EggType.json";
        public sealed record EggTypeJson(int EggTypeId, string Name, string Identifier, string JapaneseName, double LowerEchelonChance, double MiddleEchelonChance, double UpperEchelonChance);
        public static List<EggTypeJson> GetEggTypesJson() => JsonUtils.GetJsonObject<List<EggTypeJson>>(ResourcePath) ?? [];
    }
}
