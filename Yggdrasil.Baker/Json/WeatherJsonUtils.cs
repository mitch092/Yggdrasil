using System.Collections.Generic;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class WeatherJsonUtils
    {
        public static string GetResourcePath(Game game) => JsonUtils.GetResourcePath(game, "raw", "Weather");

        /// <summary>
        /// A row of Weather.json: sun or precipitation, in DQM3. A Monster only appears at a location in some weather.
        /// </summary>
        public sealed record WeatherJson(int WeatherId, string Name);

        public static List<WeatherJson> GetWeathersJson(Game game) => JsonUtils.GetJsonList(GetResourcePath(game), GameJsonContext.Default.ListWeatherJson);
    }
}
