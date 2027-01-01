using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Utilities;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace digioz.Portal.Pages.Games
{
    /// <summary>
    /// Lets members edit their own listings. Administrators are sent to the admin editor.
    /// </summary>
    [Authorize]
    public class EditModel : GameEditPageModel
    {
        private readonly IUserHelper _userHelper;
        private readonly IPluginService _pluginService;

        public EditModel(IGameService gameService, IGameGenreService genreService, IPlatformService platformService,
            IGameImageStorage images, IUserHelper userHelper, IPluginService pluginService, ILogger<EditModel> logger)
            : base(gameService, genreService, platformService, images, logger)
        {
            _userHelper = userHelper;
            _pluginService = pluginService;
        }

        public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            if (!GamesPageModel.IsAvailable(User, _pluginService))
            {
                context.Result = NotFound();
            }
        }

        public IActionResult OnGet()
        {
            var denied = Authorize(out var game);
            if (denied != null)
            {
                return denied;
            }

            ShowGame(game!);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var denied = Authorize(out var game);
            if (denied != null)
            {
                return denied;
            }

            // Changes by a member go back to an administrator before they are public.
            switch (await SaveAsync(game!, approved: false))
            {
                case GameSaveResult.Invalid:
                    return Page();
                case GameSaveResult.NotFound:
                    return NotFound();
                default:
                    TempData["StatusMessage"] = "Your changes were saved. The listing will be public again once an administrator approves it.";
                    return RedirectToPage("/Games/Details", new { id = Id });
            }
        }

        private IActionResult? Authorize(out Game? game)
        {
            game = GameService.Get(Id);
            if (game == null)
            {
                return NotFound();
            }

            if (User.IsInRole("Administrator"))
            {
                return RedirectToPage("/Game/Edit", new { area = "Admin", id = Id });
            }

            var userId = _userHelper.GetUserIdByEmail(User.Identity?.Name ?? string.Empty);
            if (string.IsNullOrEmpty(userId) || game.UserId != userId)
            {
                // Pending games are not disclosed to other members.
                return game.Approved ? Forbid() : NotFound();
            }

            return null;
        }
    }
}
