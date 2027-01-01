using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace digioz.Portal.Pages.Games
{
    public class IndexModel : GamesPageModel
    {
        private readonly IGameService _gameService;
        private readonly IGameGenreService _genreService;
        private readonly IPlatformService _platformService;

        public IndexModel(IGameService gameService, IGameGenreService genreService, IPlatformService platformService, IPluginService pluginService)
            : base(pluginService)
        {
            _gameService = gameService;
            _genreService = genreService;
            _platformService = platformService;
        }

        [BindProperty(SupportsGet = true, Name = "search")] public string? Search { get; set; }
        [BindProperty(SupportsGet = true, Name = "genre")] public int? GenreId { get; set; }
        [BindProperty(SupportsGet = true, Name = "platform")] public int? PlatformId { get; set; }
        [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;

        public int PageSize => 12;
        public int TotalCount { get; private set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
        public bool IsFiltered => !string.IsNullOrWhiteSpace(Search) || GenreId > 0 || PlatformId > 0;

        public List<GameListItemViewModel> Games { get; private set; } = new();
        public List<SelectListItem> GenreOptions { get; private set; } = new();
        public List<SelectListItem> PlatformOptions { get; private set; } = new();

        public void OnGet()
        {
            PageNumber = Math.Max(1, PageNumber);
            Games = Load(out var totalCount);
            TotalCount = totalCount;

            if (PageNumber > TotalPages)
            {
                PageNumber = TotalPages;
                Games = Load(out _);
            }

            GenreOptions = _genreService.GetAll()
                .Select(g => new SelectListItem(g.Name, g.Id.ToString()))
                .ToList();
            PlatformOptions = _platformService.GetAll()
                .Select(p => new SelectListItem(p.Name, p.Id.ToString()))
                .ToList();
        }

        private List<GameListItemViewModel> Load(out int totalCount)
        {
            return _gameService.Search(new GameSearchCriteria
            {
                Title = Search,
                GenreId = GenreId,
                PlatformId = PlatformId,
                PageNumber = PageNumber,
                PageSize = PageSize
            }, out totalCount);
        }
    }
}
