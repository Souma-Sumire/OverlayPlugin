using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RainbowMage.OverlayPlugin
{
    internal static class JsonCompat
    {
        public static string SerializeCompact(JToken token)
        {
            if (token == null)
            {
                return null;
            }

            return JsonConvert.SerializeObject(token);
        }

        public static string ToCompactString(JToken token)
        {
            if (token == null)
            {
                return null;
            }

            if (token is JValue)
            {
                return token.ToString();
            }

            return JsonConvert.SerializeObject(token);
        }
    }
}
