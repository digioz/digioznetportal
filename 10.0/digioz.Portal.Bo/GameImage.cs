#nullable disable

namespace digioz.Portal.Bo
{
    public partial class GameImage
    {
        public const int MaxImagesPerGame = 8;

        public int Id { get; set; }
        public int GameId { get; set; }
        public string ImageUrl { get; set; }
        public int SortOrder { get; set; }

        public virtual Game Game { get; set; }
    }
}
