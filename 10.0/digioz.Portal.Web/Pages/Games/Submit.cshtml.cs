using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Utilities;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Pages.Games
{
    [Authorize]
    public class SubmitModel : GameFormPageModel
    {
        private readonly IGameService _gameService;
        private readonly IUserHelper _userHelper;
        private readonly IPluginService _pluginService;
        private readonly ILogger<SubmitModel> _logger;

        public SubmitModel(IGameService gameService, IGameGenreService genreService, IPlatformService platformService,
            IGameImageStorage images, IUserHelper userHelper, IPluginService pluginService, ILogger<SubmitModel> logger)
            : base(genreService, platformService, images)
        {
            _gameService = gameService;
            _userHelper = userHelper;
            _pluginService = pluginService;
            _logger = logger;
        }

        public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            if (!GamesPageModel.IsAvailable(User, _pluginService))
            {
                context.Result = NotFound();
            }
        }

        public void OnGet()
        {
            LoadOptions();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var userId = _userHelper.GetUserIdByEmail(User.Identity?.Name ?? string.Empty);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var uploads = ValidateInput() ? await TrySaveUploadsAsync() : null;
            if (uploads == null)
            {
                LoadOptions();
                return Page();
            }

            var game = CreateGame();
            game.UserId = userId;
            game.Approved = false;
            game.CoverImageUrl = uploads.CoverUrl;
            game.Images = uploads.PreviewUrls.Select(url => new digioz.Portal.Bo.GameImage { ImageUrl = url }).ToList();

            try
            {
                _gameService.Add(game, Input.GenreIds, Input.PlatformIds);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to save game submission from {UserId}", userId);
                DeleteUploads(uploads);
                ModelState.AddModelError(string.Empty, "Your game could not be saved. Please try again.");
                LoadOptions();
                return Page();
            }

            _logger.LogInformation("Game {GameId} submitted by {UserId}", game.Id, userId);
            TempData["StatusMessage"] = "Thanks, your game was submitted. It will be listed once an administrator approves it.";
            return RedirectToPage("/Games/Details", new { id = game.Id });
        }
    }
}
