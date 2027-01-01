using digioz.Portal.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Web.Areas.Admin.Pages
{
    public record LookupRow(int Id, string Name, int GameCount);

    /// <summary>
    /// Shared add, rename and delete handling for name-only lookup tables (genres and platforms).
    /// </summary>
    public abstract class LookupPageModel : PageModel
    {
        public const int MaxNameLength = 50;

        private readonly ILogger _logger;

        protected LookupPageModel(ILogger logger)
        {
            _logger = logger;
        }

        public abstract string EntityName { get; }
        public IReadOnlyList<LookupRow> Rows { get; private set; } = Array.Empty<LookupRow>();

        protected abstract IEnumerable<(int Id, string Name)> GetItems();
        protected abstract Dictionary<int, int> GetGameCounts();
        protected abstract bool NameExists(string name, int? excludeId);
        protected abstract void Add(string name);
        protected abstract bool Rename(int id, string name);
        protected abstract bool Delete(int id);

        public void OnGet()
        {
            var counts = GetGameCounts();
            Rows = GetItems()
                .Select(x => new LookupRow(x.Id, x.Name, counts.GetValueOrDefault(x.Id)))
                .ToList();
        }

        public IActionResult OnPostAdd(string? name)
        {
            var error = ValidateName(name, null);
            if (error != null)
            {
                return Failed(error);
            }

            return Save(() => Add(name!), $"{EntityName} added.");
        }

        public IActionResult OnPostRename(int id, string? name)
        {
            var error = ValidateName(name, id);
            if (error != null)
            {
                return Failed(error);
            }

            return Save(() => Rename(id, name!), $"{EntityName} renamed.");
        }

        public IActionResult OnPostDelete(int id)
        {
            return Save(() => Delete(id), $"{EntityName} deleted.");
        }

        private string? ValidateName(string? name, int? excludeId)
        {
            var clean = InputSanitizer.SanitizeText(name ?? string.Empty);

            if (clean.Length == 0)
            {
                return "Name is required.";
            }

            if (name!.Trim().Length > MaxNameLength)
            {
                return $"Name must not exceed {MaxNameLength} characters.";
            }

            return NameExists(name, excludeId) ? $"A {EntityName.ToLower()} with that name already exists." : null;
        }

        private IActionResult Save(Action action, string successMessage)
        {
            try
            {
                action();
                TempData["StatusMessage"] = successMessage;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to save {EntityName}", EntityName);
                TempData["ErrorMessage"] = $"The {EntityName.ToLower()} could not be saved. Please try again.";
            }

            return RedirectToPage();
        }

        private IActionResult Failed(string message)
        {
            TempData["ErrorMessage"] = message;
            return RedirectToPage();
        }
    }
}
