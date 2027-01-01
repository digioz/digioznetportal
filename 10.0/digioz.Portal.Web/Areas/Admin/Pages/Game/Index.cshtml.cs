using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace digioz.Portal.Web.Areas.Admin.Pages.Game
{
    public class IndexModel : PageModel
    {
        private readonly IGameService _gameService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(IGameService gameService, ILogger<IndexModel> logger)
        {
            _gameService = gameService;
            _logger = logger;
        }

        public IReadOnlyList<GameListItemViewModel> Items { get; private set; } = Array.Empty<GameListItemViewModel>();
        [BindProperty(SupportsGet = true)] public string? SearchQuery { get; set; }
        [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
        [BindProperty(SupportsGet = true)] public bool PendingOnly { get; set; }
        public int PageSize => 10;
        public int TotalCount { get; private set; }
        public int PendingCount { get; private set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));

        public void OnGet()
        {
            PageNumber = Math.Max(1, PageNumber);
            Items = Load(out var totalCount);
            TotalCount = totalCount;

            // Deleting the last item on a page would otherwise leave an empty page.
            if (PageNumber > TotalPages)
            {
                PageNumber = TotalPages;
                Items = Load(out _);
            }

            _gameService.Search(new GameSearchCriteria { Approved = false, PageSize = 1 }, out var pendingCount);
            PendingCount = pendingCount;
        }

        public IActionResult OnPostApprove(int id, long revision)
        {
            switch (_gameService.Approve(id, revision))
            {
                case GameApproveResult.Approved:
                    _logger.LogInformation("Game {GameId} approved by {User}", id, User.Identity?.Name);
                    TempData["StatusMessage"] = "The game was approved.";
                    break;
                case GameApproveResult.Changed:
                    TempData["ErrorMessage"] = "That listing changed after this list was loaded. Check the current version before approving it.";
                    break;
            }

            return RedirectToPage("/Game/Index", new { area = "Admin", pendingOnly = PendingOnly });
        }

        private List<GameListItemViewModel> Load(out int totalCount)
        {
            return _gameService.Search(new GameSearchCriteria
            {
                Title = SearchQuery,
                Approved = PendingOnly ? false : null,
                PageNumber = PageNumber,
                PageSize = PageSize
            }, out totalCount);
        }
    }
}
