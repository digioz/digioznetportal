using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Pages.Games;
using digioz.Portal.Utilities;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Web.Areas.Admin.Pages.Game
{
    public class AddModel : GameFormPageModel
    {
        private readonly IGameService _gameService;
        private readonly IUserHelper _userHelper;
        private readonly ILogger<AddModel> _logger;

        public AddModel(IGameService gameService, IGameGenreService genreService, IPlatformService platformService,
            IGameImageStorage images, IUserHelper userHelper, ILogger<AddModel> logger)
            : base(genreService, platformService, images)
        {
            _gameService = gameService;
            _userHelper = userHelper;
            _logger = logger;
        }

        [BindProperty] public bool Approved { get; set; } = true;

        public void OnGet()
        {
            LoadOptions();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var uploads = ValidateInput() ? await TrySaveUploadsAsync() : null;
            if (uploads == null)
            {
                LoadOptions();
                return Page();
            }

            var userId = _userHelper.GetUserIdByEmail(User.Identity?.Name ?? string.Empty);
            var game = CreateGame();
            game.UserId = string.IsNullOrEmpty(userId) ? null : userId;
            game.Approved = Approved;
            game.CoverImageUrl = uploads.CoverUrl;
            game.Images = uploads.PreviewUrls.Select(url => new digioz.Portal.Bo.GameImage { ImageUrl = url }).ToList();

            try
            {
                _gameService.Add(game, Input.GenreIds, Input.PlatformIds);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to add game {Title}", game.Title);
                DeleteUploads(uploads);
                ModelState.AddModelError(string.Empty, "The game could not be saved. Please try again.");
                LoadOptions();
                return Page();
            }

            _logger.LogInformation("Game {GameId} added by {UserId}", game.Id, userId);
            TempData["StatusMessage"] = $"'{game.Title}' was added.";
            return RedirectToPage("/Game/Index", new { area = "Admin" });
        }
    }
}
