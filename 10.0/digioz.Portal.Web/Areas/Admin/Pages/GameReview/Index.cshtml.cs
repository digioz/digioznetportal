using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace digioz.Portal.Web.Areas.Admin.Pages.GameReview
{
    public class IndexModel : PageModel
    {
        private readonly IReviewService _reviewService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(IReviewService reviewService, ILogger<IndexModel> logger)
        {
            _reviewService = reviewService;
            _logger = logger;
        }

        public IReadOnlyList<GameReviewViewModel> Items { get; private set; } = Array.Empty<GameReviewViewModel>();
        [BindProperty(SupportsGet = true)] public string? SearchQuery { get; set; }
        [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
        public int PageSize => 10;
        public int TotalCount { get; private set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));

        public void OnGet()
        {
            PageNumber = Math.Max(1, PageNumber);
            Items = _reviewService.AdminSearch(SearchQuery!, (PageNumber - 1) * PageSize, PageSize, out var totalCount);
            TotalCount = totalCount;

            if (PageNumber > TotalPages)
            {
                PageNumber = TotalPages;
                Items = _reviewService.AdminSearch(SearchQuery!, (PageNumber - 1) * PageSize, PageSize, out _);
            }
        }

        public IActionResult OnPostDelete(int id)
        {
            var result = _reviewService.Delete(id, string.Empty, isModerator: true);
            if (result == ReviewDeleteResult.Deleted)
            {
                _logger.LogInformation("Review {ReviewId} removed by moderator {User}", id, User.Identity?.Name);
                TempData["StatusMessage"] = "Review removed.";
            }

            return RedirectToPage(new { SearchQuery, PageNumber });
        }
    }
}
