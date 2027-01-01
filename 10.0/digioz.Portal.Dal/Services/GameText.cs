using System.Net;
using digioz.Portal.Utilities;

namespace digioz.Portal.Dal.Services
{
    internal static class GameText
    {
        /// <summary>
        /// Strips markup from plain-text input. The result is stored unencoded because Razor encodes on output.
        /// </summary>
        public static string Clean(string input)
        {
            return WebUtility.HtmlDecode(InputSanitizer.SanitizeText(input)).Trim();
        }
    }
}
