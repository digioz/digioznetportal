using System;
using System.Collections.Generic;

#nullable disable

namespace digioz.Portal.Bo.ViewModels
{
    public class GameSearchCriteria
    {
        public string Title { get; set; }
        public int? GenreId { get; set; }
        public int? PlatformId { get; set; }
        /// <summary>
        /// Defaults to approved games only. Null returns every game.
        /// </summary>
        public bool? Approved { get; set; } = true;
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 12;
    }

    public class GameListItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public DateTime ReleaseDate { get; set; }
        public string CoverImageUrl { get; set; }
        public bool Approved { get; set; }
        public GameLicenseType LicenseType { get; set; }
        public DateTime? UpdatedAt { get; set; }
        /// <inheritdoc cref="Game.Revision"/>
        public long Revision => UpdatedAt?.Ticks ?? 0;
        public double? AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public List<string> Genres { get; set; } = new();
        public List<string> Platforms { get; set; } = new();
    }

    public class GameLinkViewModel
    {
        public string Label { get; set; }
        public string Url { get; set; }
    }

    public class GameImageViewModel
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; }
    }

    public class GameDetailsViewModel : GameListItemViewModel
    {
        public string Description { get; set; }
        public string UserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<GameLinkViewModel> Downloads { get; set; } = new();
        public List<GameLinkViewModel> ExternalLinks { get; set; } = new();
        public List<GameImageViewModel> Images { get; set; } = new();
    }

    public class GameReviewViewModel
    {
        public int Id { get; set; }
        public int GameId { get; set; }
        public string GameTitle { get; set; }
        public string UserId { get; set; }
        public string ReviewerName { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
