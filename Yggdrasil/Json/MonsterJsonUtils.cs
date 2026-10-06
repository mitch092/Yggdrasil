using System;
using System.Collections.Generic;
using System.Text;

namespace Yggdrasil.Json
{
    public static class MonsterJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.raw.Monster.json";
        public sealed record MonsterJson();
        public static List<MonsterJson> GetMonstersJson() => JsonUtils.GetJsonObject<List<MonsterJson>>(ResourcePath) ?? [];
    }
}
