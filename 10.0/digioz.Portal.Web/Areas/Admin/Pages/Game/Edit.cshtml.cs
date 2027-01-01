using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Pages.Games;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace digioz.Portal.Web.Areas.Admin.Pages.Game
{
    public class EditModel : GameEditPageModel
    {
        public EditModel(IGameService gameService, IGameGenreService genreService, IPlatformService platformService,
            IGameImageStorage images, ILogger<EditModel> logger)
            : base(gameService, genreService, platformService, images, logger)
        {
        }

        [BindProperty] public bool Approved { get; set; }

        public IActionResult OnGet()
        {
            var game = GameService.Get(Id);
            if (game == null)
            {
                return RedirectToPage("/Game/Index", new { area = "Admin" });
            }

            Approved = game.Approved;
            ShowGame(game);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var game = GameService.Get(Id);
            if (game == null)
            {
                return RedirectToPage("/Game/Index", new { area = "Admin" });
            }

            var result = await SaveAsync(game, Approved);
            if (result == GameSaveResult.Invalid)
            {
                return Page();
            }

            if (result == GameSaveResult.Saved)
            {
                TempData["StatusMessage"] = $"'{game.Title}' was saved.";
            }

            return RedirectToPage("/Game/Index", new { area = "Admin" });
        }
    }
}
