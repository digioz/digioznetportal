using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

#nullable disable

namespace digioz.Portal.Bo
{
    public partial class Game
    {
        public const string PluginName = "Games";

        public int Id { get; set; }
        [Required]
        [StringLength(150)]
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime ReleaseDate { get; set; }
        [StringLength(500)]
        public string CoverImageUrl { get; set; }
        [StringLength(450)]
        public string UserId { get; set; }
        public GameLicenseType LicenseType { get; set; }
        /// <summary>
        /// Only approved games are shown to the public.
        /// </summary>
        public bool Approved { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Identifies the version of the listing a user was shown. Not stored.
        /// </summary>
        public long Revision => UpdatedAt?.Ticks ?? 0;

        public virtual ICollection<GameGenreMap> GameGenreMaps { get; set; } = new List<GameGenreMap>();
        public virtual ICollection<GamePlatform> GamePlatforms { get; set; } = new List<GamePlatform>();
        public virtual ICollection<GameLink> Links { get; set; } = new List<GameLink>();
        public virtual ICollection<GameImage> Images { get; set; } = new List<GameImage>();
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
