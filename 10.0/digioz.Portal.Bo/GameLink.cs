using System;

#nullable disable

namespace digioz.Portal.Bo
{
    public enum GameLinkType
    {
        Download = 0,
        External = 1
    }

    public partial class GameLink
    {
        public const int MaxLabelLength = 100;
        public const int MaxUrlLength = 2000;
        public const int MaxLinksPerType = 20;

        public int Id { get; set; }
        public int GameId { get; set; }
        public GameLinkType LinkType { get; set; }
        public string Label { get; set; }
        public string Url { get; set; }
        public int SortOrder { get; set; }

        public virtual Game Game { get; set; }

        /// <summary>
        /// Only absolute http and https addresses are accepted, so a stored link can never run script.
        /// </summary>
        public static bool IsValidUrl(string url)
        {
            var value = url?.Trim();
            return !string.IsNullOrEmpty(value)
                && value.Length <= MaxUrlLength
                && Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && !string.IsNullOrEmpty(uri.Host);
        }
    }
}
