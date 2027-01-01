namespace digioz.Portal.Bo
{
    /// <summary>
    /// How a game is paid for or licensed. The numbers are stored in the database, so do not reorder them.
    /// </summary>
    public enum GameLicenseType
    {
        NotSpecified = 0,
        Free = 1,
        Paid = 2,
        Patreon = 3,
        OpenSource = 4
    }

    public static class GameLicenseTypeExtensions
    {
        public static string ToDisplayName(this GameLicenseType type)
        {
            return type switch
            {
                GameLicenseType.Free => "Free",
                GameLicenseType.Paid => "Paid / Commercial",
                GameLicenseType.Patreon => "Paid / Patreon",
                GameLicenseType.OpenSource => "Open Source",
                _ => "Not specified"
            };
        }
    }
}
