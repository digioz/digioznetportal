using System.ComponentModel.DataAnnotations;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Pages.Games
{
    public enum GameSaveResult
    {
        Saved,
        Invalid,
        NotFound
    }

    /// <summary>
    /// Loading and saving shared by the administrator and owner edit pages. Callers authorize access.
    /// </summary>
    public abstract class GameEditPageModel : GameFormPageModel
    {
        private readonly ILogger _logger;

        protected GameEditPageModel(IGameService gameService, IGameGenreService genreService, IPlatformService platformService,
            IGameImageStorage images, ILogger logger)
            : base(genreService, platformService, images)
        {
            GameService = gameService;
            _logger = logger;
        }

        protected IGameService GameService { get; }

        [BindProperty(SupportsGet = true)] public int Id { get; set; }

        /// <summary>
        /// The <see cref="Game.Revision"/> the form was loaded from.
        /// </summary>
        [BindProperty] public long Revision { get; set; }

        [BindProperty]
        [Display(Name = "Remove cover image")]
        public bool RemoveCover { get; set; }

        [BindProperty] public List<int> RemoveImageIds { get; set; } = new();

        protected void ShowGame(Game game)
        {
            Input = new GameInputModel
            {
                Title = game.Title,
                Description = game.Description,
                ReleaseDate = game.ReleaseDate,
                LicenseType = game.LicenseType,
                GenreIds = game.GameGenreMaps.Select(x => x.GameGenreId).ToList(),
                PlatformIds = game.GamePlatforms.Select(x => x.PlatformId).ToList(),
                Downloads = ToInput(game, GameLinkType.Download),
                ExternalLinks = ToInput(game, GameLinkType.External)
            };
            Revision = game.Revision;
            ShowCurrentImages(game);
            LoadOptions();
        }

        protected async Task<GameSaveResult> SaveAsync(Game game, bool approved)
        {
            var oldCoverUrl = game.CoverImageUrl;
            ShowCurrentImages(game);

            // The kept cover and previews come from the current game, so a stale form could publish unseen ones.
            if (Revision != game.Revision)
            {
                ModelState.AddModelError(string.Empty, "This listing was changed after you opened it. Reload the page and make your changes again.");
                LoadOptions();
                return GameSaveResult.Invalid;
            }

            var keptUrls = CurrentImages.Where(x => !RemoveImageIds.Contains(x.Id)).Select(x => x.ImageUrl).ToList();
            var removedUrls = CurrentImages.Where(x => RemoveImageIds.Contains(x.Id)).Select(x => x.ImageUrl).ToList();

            var uploads = ValidateInput(keptUrls.Count) ? await TrySaveUploadsAsync() : null;
            if (uploads == null)
            {
                LoadOptions();
                return GameSaveResult.Invalid;
            }

            var update = CreateGame();
            update.Id = game.Id;
            update.Approved = approved;
            update.CoverImageUrl = uploads.CoverUrl ?? (RemoveCover ? null : oldCoverUrl);
            update.Images = keptUrls.Concat(uploads.PreviewUrls)
                .Select(url => new GameImage { ImageUrl = url })
                .ToList();

            try
            {
                if (!GameService.Update(update, Input.GenreIds, Input.PlatformIds))
                {
                    DeleteUploads(uploads);
                    return GameSaveResult.NotFound;
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to update game {GameId}", update.Id);
                DeleteUploads(uploads);
                ModelState.AddModelError(string.Empty, "The game could not be saved. Please try again.");
                LoadOptions();
                return GameSaveResult.Invalid;
            }

            if (oldCoverUrl != update.CoverImageUrl)
            {
                Images.Delete(oldCoverUrl);
            }
            removedUrls.ForEach(Images.Delete);

            _logger.LogInformation("Game {GameId} updated by {User}", update.Id, User.Identity?.Name);
            return GameSaveResult.Saved;
        }

        private void ShowCurrentImages(Game game)
        {
            CurrentCoverUrl = game.CoverImageUrl;
            CurrentImages = game.Images
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                .Select(x => new GameImageViewModel { Id = x.Id, ImageUrl = x.ImageUrl })
                .ToList();
        }

        private static List<GameLinkInput> ToInput(Game game, GameLinkType type)
        {
            return game.Links.Where(x => x.LinkType == type)
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                .Select(x => new GameLinkInput { Label = x.Label, Url = x.Url })
                .ToList();
        }
    }
}
