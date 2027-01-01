using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Yggdrasil.Main;

namespace Yggdrasil.Baker.Json
{
    public static class JsonUtils
    {
        /// <summary>
        /// The name of the game's folder under Data, which is also part of the name of its embedded resources.
        /// </summary>
        public static string GetDataFolder(Game game) => game switch
        {
            Game.Dqm3 => "Dqm3",
            Game.Dqm4 => "Dqm4",
            _ => throw new ArgumentOutOfRangeException(nameof(game), game, "There is no data for this game."),
        };

        /// <summary>
        /// The name of the embedded resource that holds a data file: Yggdrasil.Baker.Data.[game].[folder].[file].json.
        /// The files are under Data in this project, and they are part of this program: it needs nothing else to do its work, and neither does a test that reads them.
        /// </summary>
        public static string GetResourcePath(Game game, string folder, string file) => $"Yggdrasil.Baker.Data.{GetDataFolder(game)}.{folder}.{file}.json";

        /// <summary>
        /// Reads an embedded json resource. Returns null if there is no such resource, which is how a table that a game does not have shows up.
        /// The type information comes from GameJsonContext, so that nothing here needs reflection.
        /// </summary>
        public static T? GetJsonObject<T>(string jsonResourceName, JsonTypeInfo<T> typeInfo)
        {
            using Stream? stream = typeof(JsonUtils).Assembly.GetManifestResourceStream(jsonResourceName);
            if (stream != null)
            {
                try
                {
                    return JsonSerializer.Deserialize(stream, typeInfo);
                }
                catch (JsonException exception)
                {
                    // With the name of the file: this message is all that a build shows of what went wrong.
                    throw new InvalidDataException($"{jsonResourceName}: {exception.Message}", exception);
                }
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
