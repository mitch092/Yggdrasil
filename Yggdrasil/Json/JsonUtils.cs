using System.IO;
using System.Text.Json;

namespace Yggdrasil.Json
{
    public static class JsonUtils
    {
        public static T? GetJsonObject<T>(string jsonResourceName)
        {
            using Stream? stream = typeof(JsonUtils).Assembly.GetManifestResourceStream(jsonResourceName);
            if (stream != null)
            {
                return JsonSerializer.Deserialize<T>(stream);
            }
            return default;
        }
    }
}
