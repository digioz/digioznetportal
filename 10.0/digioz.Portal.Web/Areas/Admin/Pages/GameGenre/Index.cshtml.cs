using digioz.Portal.Dal.Services.Interfaces;

namespace digioz.Portal.Web.Areas.Admin.Pages.GameGenre
{
    public class IndexModel : LookupPageModel
    {
        private readonly IGameGenreService _service;

        public IndexModel(IGameGenreService service, ILogger<IndexModel> logger) : base(logger)
        {
            _service = service;
        }

        public override string EntityName => "Genre";

        protected override IEnumerable<(int Id, string Name)> GetItems() => _service.GetAll().Select(g => (g.Id, g.Name));
        protected override Dictionary<int, int> GetGameCounts() => _service.GetGameCounts();
        protected override bool NameExists(string name, int? excludeId) => _service.NameExists(name, excludeId);
        protected override void Add(string name) => _service.Add(new digioz.Portal.Bo.GameGenre { Name = name });
        protected override bool Rename(int id, string name) => _service.Rename(id, name);
        protected override bool Delete(int id) => _service.Delete(id);
    }
}
