using System;
using System.ComponentModel.DataAnnotations;

#nullable disable

namespace digioz.Portal.Bo
{
    public partial class Review
    {
        public const int MinRating = 1;
        public const int MaxRating = 5;
        public const int MaxCommentLength = 2000;

        public int Id { get; set; }
        public int GameId { get; set; }
        [StringLength(450)]
        public string UserId { get; set; }
        [Range(MinRating, MaxRating)]
        public int Rating { get; set; }
        [StringLength(MaxCommentLength)]
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public virtual Game Game { get; set; }
    }
}
