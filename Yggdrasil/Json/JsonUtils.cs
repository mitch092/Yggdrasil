using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Yggdrasil.Main;

namespace Yggdrasil.Json
{
    public static class JsonUtils
    {
        /// <summary>
        /// The name of the embedded resource that holds a data file: Yggdrasil.Data.[game].[folder].[file].json.
        /// </summary>
        public static string GetResourcePath(Game game, string folder, string file) => $"Yggdrasil.Data.{GameUtils.GetDataFolder(game)}.{folder}.{file}.json";

        /// <summary>
        /// Reads an embedded json resource. Returns null if there is no such resource, which is how a table that a game does not have shows up.
        /// The type information comes from GameJsonContext, so that nothing here needs reflection, which the trimmed web app could not rely on.
        /// </summary>
        public static T? GetJsonObject<T>(string jsonResourceName, JsonTypeInfo<T> typeInfo)
        {
            using Stream? stream = typeof(JsonUtils).Assembly.GetManifestResourceStream(jsonResourceName);
            if (stream != null)
            {
                return JsonSerializer.Deserialize(stream, typeInfo);
            }
            return default;
        }

        /// <summary>
        /// Reads an embedded json resource that holds a list. Returns an empty list if there is no such resource.
        /// </summary>
        public static List<T> GetJsonList<T>(string jsonResourceName, JsonTypeInfo<List<T>> typeInfo) => GetJsonObject(jsonResourceName, typeInfo) ?? [];
    }

    /// <summary>
    /// Source generated serialization code for every record that is read from the data files.
    /// A new data file needs its record listed here.
    /// </summary>
    [JsonSerializable(typeof(List<MonsterJsonUtils.MonsterJson>))]
    [JsonSerializable(typeof(List<MonsterSynthesisJsonUtils.MonsterSynthesisJson>))]
    [JsonSerializable(typeof(List<MonsterLocationJsonUtils.MonsterLocationJson>))]
    [JsonSerializable(typeof(List<LocationJsonUtils.LocationJson>))]
    [JsonSerializable(typeof(List<SeasonJsonUtils.SeasonJson>))]
    [JsonSerializable(typeof(List<WeatherJsonUtils.WeatherJson>))]
    [JsonSerializable(typeof(List<TimeOfDayJsonUtils.TimeOfDayJson>))]
    [JsonSerializable(typeof(List<EnvironmentJsonUtils.EnvironmentJson>))]
    [JsonSerializable(typeof(List<EggTypeJsonUtils.EggTypeJson>))]
    [JsonSerializable(typeof(List<LocationProgressionJsonUtils.LocationProgression>))]
    [JsonSerializable(typeof(List<EggGradeUnlockJsonUtils.EggGradeUnlockJson>))]
    [JsonSerializable(typeof(List<HardToScoutJsonUtils.HardToScoutJson>))]
    internal sealed partial class GameJsonContext : JsonSerializerContext;
}
