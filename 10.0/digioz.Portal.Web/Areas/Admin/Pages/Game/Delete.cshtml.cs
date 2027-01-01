using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace digioz.Portal.Web.Areas.Admin.Pages.Game
{
    public class DeleteModel : PageModel
    {
        private readonly IGameService _gameService;
        private readonly IGameImageStorage _images;
        private readonly ILogger<DeleteModel> _logger;

        public DeleteModel(IGameService gameService, IGameImageStorage images, ILogger<DeleteModel> logger)
        {
            _gameService = gameService;
            _images = images;
            _logger = logger;
        }

        [BindProperty(SupportsGet = true)] public int Id { get; set; }
        public GameDetailsViewModel? Item { get; private set; }

        public IActionResult OnGet()
        {
            Item = _gameService.GetDetails(Id);
            if (Item == null)
            {
                return RedirectToPage("/Game/Index", new { area = "Admin" });
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            var item = _gameService.GetDetails(Id);
            if (item != null && _gameService.Delete(Id))
            {
                _images.Delete(item.CoverImageUrl);
                item.Images.ForEach(x => _images.Delete(x.ImageUrl));
                _logger.LogInformation("Game {GameId} deleted", Id);
                TempData["StatusMessage"] = $"'{item.Title}' was deleted.";
            }

            return RedirectToPage("/Game/Index", new { area = "Admin" });
        }
    }
}
