#nullable disable

namespace digioz.Portal.Bo
{
    public partial class GameGenreMap
    {
        public int GameId { get; set; }
        public int GameGenreId { get; set; }

        public virtual Game Game { get; set; }
        public virtual GameGenre GameGenre { get; set; }
    }
}
