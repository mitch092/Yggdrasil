using System.Collections.Generic;

namespace Yggdrasil.Json
{
    public static class MonsterJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.raw.Monster.json";
        public sealed record MonsterJson(
            int MonsterId,
            int FamilyId,
            int RankId,
            int? Number,
            string Name,
            string? JapaneseName,
            string? FrenchName,
            string Identifier,
            int? HP,
            int? MP,
            int? Att,
            int? Def,
            int? Agi,
            int? Wis,
            int? MaxHP,
            int? MaxMP,
            int? MaxAtt,
            int? MaxDef,
            int? MaxAgi,
            int? MaxWis,
            string? Trivia,
            int? EggTypeId,
            string? Notes);

        public static List<MonsterJson> GetMonstersJson() => JsonUtils.GetJsonObject<List<MonsterJson>>(ResourcePath) ?? [];
    }
}
