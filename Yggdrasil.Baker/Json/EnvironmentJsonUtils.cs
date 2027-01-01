using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class EnvironmentJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "Environment");

        /// <summary>
        /// A row of Environment.json: where at a location a Monster of DQM4 appears: out in the open, in precipitation, or hidden.
        /// </summary>
        public sealed record EnvironmentJson(int EnvironmentId, string Name);

        public static List<EnvironmentJson> GetEnvironmentsJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListEnvironmentJson);
    }
}
