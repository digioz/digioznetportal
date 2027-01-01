using System.ComponentModel.DataAnnotations;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Utilities;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace digioz.Portal.Pages.Games
{
    public class GameLinkInput
    {
        public string? Label { get; set; }
        public string? Url { get; set; }

        public bool IsBlank => string.IsNullOrWhiteSpace(Label) && string.IsNullOrWhiteSpace(Url);
    }

    public class GameInputModel
    {
        [Required(ErrorMessage = "Title is required.")]
        [StringLength(150, ErrorMessage = "Title must not exceed 150 characters.")]
        public string Title { get; set; } = string.Empty;

        [StringLength(10000, ErrorMessage = "Description must not exceed 10000 characters.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Release date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Release date")]
        public DateTime? ReleaseDate { get; set; }

        [Display(Name = "Payment / license type")]
        public GameLicenseType LicenseType { get; set; }

        // Nullable so MVC does not add an implicit "required" rule to these optional selects.
        [Display(Name = "Genres")]
        public List<int>? GenreIds { get; set; } = new();

        [Display(Name = "Platforms")]
        public List<int>? PlatformIds { get; set; } = new();

        public List<GameLinkInput> Downloads { get; set; } = new();
        public List<GameLinkInput> ExternalLinks { get; set; } = new();
    }

    public class GameUploads
    {
        public string? CoverUrl { get; set; }
        public List<string> PreviewUrls { get; } = new();
    }

    /// <summary>
    /// Shared state, validation and uploads for the game add, edit and submit forms.
    /// </summary>
    public abstract class GameFormPageModel : PageModel
    {
        private readonly IGameGenreService _genreService;
        private readonly IPlatformService _platformService;

        protected GameFormPageModel(IGameGenreService genreService, IPlatformService platformService, IGameImageStorage images)
        {
            _genreService = genreService;
            _platformService = platformService;
            Images = images;
        }

        protected IGameImageStorage Images { get; }

        [BindProperty] public GameInputModel Input { get; set; } = new();
        [BindProperty] public IFormFile? CoverImageFile { get; set; }
        [BindProperty] public List<IFormFile> PreviewImageFiles { get; set; } = new();

        public string? CurrentCoverUrl { get; protected set; }
        public List<GameImageViewModel> CurrentImages { get; protected set; } = new();
        public List<SelectListItem> GenreOptions { get; private set; } = new();
        public List<SelectListItem> PlatformOptions { get; private set; } = new();

        protected void LoadOptions()
        {
            GenreOptions = _genreService.GetAll()
                .Select(g => new SelectListItem(g.Name, g.Id.ToString()))
                .ToList();
            PlatformOptions = _platformService.GetAll()
                .Select(p => new SelectListItem(p.Name, p.Id.ToString()))
                .ToList();
        }

        protected bool ValidateInput(int keptImageCount = 0)
        {
            // A title made only of markup would be empty once sanitized.
            if (!string.IsNullOrWhiteSpace(Input.Title) && InputSanitizer.SanitizeText(Input.Title).Length == 0)
            {
                ModelState.AddModelError("Input.Title", "Title is required.");
            }

            ValidateLinks(Input.Downloads, "Input.Downloads", labelRequired: true);
            ValidateLinks(Input.ExternalLinks, "Input.ExternalLinks", labelRequired: false);

            if (keptImageCount + PreviewImageFiles.Count > GameImage.MaxImagesPerGame)
            {
                ModelState.AddModelError(nameof(PreviewImageFiles), $"A game can have up to {GameImage.MaxImagesPerGame} preview images.");
            }

            if ((CoverImageFile?.Length ?? 0) + PreviewImageFiles.Sum(f => f.Length) > GameImageStorage.MaxUploadBytes)
            {
                ModelState.AddModelError(nameof(PreviewImageFiles), "The images selected together must be 25 MB or smaller.");
            }

            return ModelState.IsValid;
        }

        /// <summary>
        /// Saves the uploaded images. Returns null after recording a model error when any upload is rejected.
        /// </summary>
        protected async Task<GameUploads?> TrySaveUploadsAsync()
        {
            var uploads = new GameUploads();

            if (CoverImageFile != null)
            {
                var result = await Images.SaveAsync(CoverImageFile, GameImageStorage.CoverDimension);
                if (!result.Success)
                {
                    ModelState.AddModelError(nameof(CoverImageFile), result.Error!);
                    return null;
                }
                uploads.CoverUrl = result.Url;
            }

            foreach (var file in PreviewImageFiles)
            {
                var result = await Images.SaveAsync(file, GameImageStorage.PreviewDimension);
                if (!result.Success)
                {
                    ModelState.AddModelError(nameof(PreviewImageFiles), result.Error!);
                    DeleteUploads(uploads);
                    return null;
                }
                uploads.PreviewUrls.Add(result.Url!);
            }

            return uploads;
        }

        protected void DeleteUploads(GameUploads uploads)
        {
            Images.Delete(uploads.CoverUrl);
            uploads.PreviewUrls.ForEach(Images.Delete);
        }

        /// <summary>
        /// Builds a game from the form fields. Images, ownership and approval are left to the caller.
        /// </summary>
        protected Game CreateGame()
        {
            return new Game
            {
                Title = Input.Title,
                Description = Input.Description,
                ReleaseDate = Input.ReleaseDate!.Value,
                LicenseType = Input.LicenseType,
                Links = ToLinks(Input.Downloads, GameLinkType.Download)
                    .Concat(ToLinks(Input.ExternalLinks, GameLinkType.External))
                    .ToList()
            };
        }

        private static IEnumerable<GameLink> ToLinks(List<GameLinkInput> links, GameLinkType type)
        {
            return links.Where(x => !x.IsBlank)
                .Select(x => new GameLink { LinkType = type, Label = x.Label, Url = x.Url });
        }

        private void ValidateLinks(List<GameLinkInput> links, string key, bool labelRequired)
        {
            if (links.Count(x => !x.IsBlank) > GameLink.MaxLinksPerType)
            {
                ModelState.AddModelError(key, $"Add no more than {GameLink.MaxLinksPerType} links.");
            }

            for (var i = 0; i < links.Count; i++)
            {
                var link = links[i];
                if (link.IsBlank)
                {
                    continue;
                }

                if (!GameLink.IsValidUrl(link.Url))
                {
                    ModelState.AddModelError($"{key}[{i}].Url", "Enter a full web address starting with http:// or https://.");
                }

                if (labelRequired && InputSanitizer.SanitizeText(link.Label!).Length == 0)
                {
                    ModelState.AddModelError($"{key}[{i}].Label", "Say what this download is for.");
                }
                else if (link.Label?.Trim().Length > GameLink.MaxLabelLength)
                {
                    ModelState.AddModelError($"{key}[{i}].Label", $"Labels must not exceed {GameLink.MaxLabelLength} characters.");
                }
            }
        }
    }
}
