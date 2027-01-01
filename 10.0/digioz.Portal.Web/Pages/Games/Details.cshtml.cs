using System.ComponentModel.DataAnnotations;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Pages.Games
{
    public class ReviewInputModel
    {
        private string? _comment;

        [Required(ErrorMessage = "Please choose a rating.")]
        [Range(Review.MinRating, Review.MaxRating, ErrorMessage = "Rating must be between 1 and 5.")]
        public int? Rating { get; set; }

        [Required(ErrorMessage = "Please write a short review.")]
        [StringLength(Review.MaxCommentLength, ErrorMessage = "Reviews must not exceed 2000 characters.")]
        [Display(Name = "Your review")]
        public string? Comment
        {
            get => _comment;
            // Browsers submit line breaks as CRLF but count them as one character against maxlength.
            set => _comment = value?.Replace("\r\n", "\n");
        }
    }

    public class DetailsModel : GamesPageModel
    {
        private readonly IGameService _gameService;
        private readonly IReviewService _reviewService;
        private readonly IUserHelper _userHelper;
        private readonly ILogger<DetailsModel> _logger;

        public DetailsModel(IGameService gameService, IReviewService reviewService, IUserHelper userHelper, ILogger<DetailsModel> logger, IPluginService pluginService)
            : base(pluginService)
        {
            _gameService = gameService;
            _reviewService = reviewService;
            _userHelper = userHelper;
            _logger = logger;
        }

        public const int ReviewPageSize = 10;

        [BindProperty] public ReviewInputModel ReviewInput { get; set; } = new();
        [BindProperty(SupportsGet = true, Name = "reviewPage")] public int ReviewPage { get; set; } = 1;

        public int ReviewPageCount => Math.Max(1, (int)Math.Ceiling((double)Game.ReviewCount / ReviewPageSize));
        public GameDetailsViewModel Game { get; private set; } = new();
        public List<GameReviewViewModel> Reviews { get; private set; } = new();
        public string? CurrentUserId { get; private set; }
        public bool IsOwner => CurrentUserId != null && Game.UserId == CurrentUserId;
        public Review? UserReview { get; private set; }

        public IActionResult OnGet(int id)
        {
            if (!Load(id))
            {
                return NotFound();
            }

            if (UserReview != null)
            {
                ReviewInput = new ReviewInputModel { Rating = UserReview.Rating, Comment = UserReview.Comment };
            }

            return Page();
        }

        public IActionResult OnPostApprove(int id, long revision)
        {
            if (!User.IsInRole("Administrator"))
            {
                return Forbid();
            }

            switch (_gameService.Approve(id, revision))
            {
                case GameApproveResult.NotFound:
                    return NotFound();
                case GameApproveResult.Changed:
                    TempData["ErrorMessage"] = "This listing changed after you opened it. Check the current version before approving it.";
                    break;
                default:
                    _logger.LogInformation("Game {GameId} approved by {UserId}", id, GetUserId());
                    TempData["StatusMessage"] = "The game is approved and now listed.";
                    break;
            }

            return RedirectToPage(new { id });
        }

        public IActionResult OnPostReview(int id)
        {
            var userId = GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    switch (_reviewService.Save(id, userId, ReviewInput.Rating!.Value, ReviewInput.Comment!))
                    {
                        case ReviewSaveResult.Created:
                            TempData["StatusMessage"] = "Thanks, your review was posted.";
                            return RedirectToPage(new { id });
                        case ReviewSaveResult.Updated:
                            TempData["StatusMessage"] = "Your review was updated.";
                            return RedirectToPage(new { id });
                        case ReviewSaveResult.GameNotFound:
                            return NotFound();
                        default:
                            ModelState.AddModelError("ReviewInput.Comment", "Please write a short review.");
                            break;
                    }
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Failed to save review for game {GameId} by {UserId}", id, userId);
                    ModelState.AddModelError(string.Empty, "Your review could not be saved. Please try again.");
                }
            }

            return Load(id) ? Page() : NotFound();
        }

        public IActionResult OnPostDeleteReview(int id, int reviewId)
        {
            var userId = GetUserId();
            if (userId == null)
            {
                return Challenge();
            }

            switch (_reviewService.Delete(reviewId, userId, User.IsInRole("Administrator")))
            {
                case ReviewDeleteResult.Forbidden:
                    _logger.LogWarning("User {UserId} attempted to delete review {ReviewId} without permission", userId, reviewId);
                    return Forbid();
                case ReviewDeleteResult.Deleted:
                    _logger.LogInformation("Review {ReviewId} deleted by {UserId}", reviewId, userId);
                    TempData["StatusMessage"] = "The review was deleted.";
                    break;
            }

            return RedirectToPage(new { id, reviewPage = ReviewPage > 1 ? ReviewPage : (int?)null });
        }

        private bool Load(int id)
        {
            var game = _gameService.GetDetails(id);
            if (game == null)
            {
                return false;
            }

            CurrentUserId = GetUserId();

            // A pending game is visible only to administrators and the member who submitted it.
            if (!game.Approved && !User.IsInRole("Administrator")
                && (CurrentUserId == null || game.UserId != CurrentUserId))
            {
                return false;
            }

            Game = game;
            ReviewPage = Math.Clamp(ReviewPage, 1, ReviewPageCount);
            Reviews = _reviewService.GetByGame(id, ReviewPage, ReviewPageSize);
            UserReview = CurrentUserId == null ? null : _reviewService.GetUserReview(id, CurrentUserId);
            return true;
        }

        private string? GetUserId()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var userId = _userHelper.GetUserIdByEmail(User.Identity.Name!);
            return string.IsNullOrEmpty(userId) ? null : userId;
        }
    }
}
