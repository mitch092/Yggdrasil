using System;
using System.Collections.Generic;
using System.Text;

namespace Yggdrasil.Json
{
    public static class FamilyJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.raw.Family.json";
        public sealed record FamilyJson(int FamilyId, string Name, string Identifier, string JapaneseName, int? BonusHP, int? BonusMP, int? BonusAtt, int? BonusDef, int? BonusAgi, int? BonusWis, int Order);
        public static List<FamilyJson> GetFamiliesJson() => JsonUtils.GetJsonObject<List<FamilyJson>>(ResourcePath) ?? [];
    }
}
