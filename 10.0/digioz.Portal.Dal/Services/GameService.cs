using System;
using System.Collections.Generic;
using System.Linq;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Dal.Services
{
    public class GameService : IGameService
    {
        private const int MaxPageSize = 100;

        private readonly digiozPortalContext _context;

        public GameService(digiozPortalContext context)
        {
            _context = context;
        }

        public Game Get(int id)
        {
            return _context.Games
                .Include(g => g.GameGenreMaps)
                .Include(g => g.GamePlatforms)
                .Include(g => g.Links)
                .Include(g => g.Images)
                .AsSplitQuery()
                .FirstOrDefault(g => g.Id == id);
        }

        public GameDetailsViewModel GetDetails(int id)
        {
            return _context.Games
                .AsNoTracking()
                .Where(g => g.Id == id)
                .Select(g => new GameDetailsViewModel
                {
                    Id = g.Id,
                    Title = g.Title,
                    Description = g.Description,
                    ReleaseDate = g.ReleaseDate,
                    CoverImageUrl = g.CoverImageUrl,
                    Approved = g.Approved,
                    LicenseType = g.LicenseType,
                    UserId = g.UserId,
                    CreatedAt = g.CreatedAt,
                    UpdatedAt = g.UpdatedAt,
                    AverageRating = g.Reviews.Average(r => (double?)r.Rating),
                    ReviewCount = g.Reviews.Count,
                    Genres = g.GameGenreMaps.OrderBy(x => x.GameGenre.Name).Select(x => x.GameGenre.Name).ToList(),
                    Platforms = g.GamePlatforms.OrderBy(x => x.Platform.Name).Select(x => x.Platform.Name).ToList(),
                    Downloads = g.Links.Where(x => x.LinkType == GameLinkType.Download)
                        .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                        .Select(x => new GameLinkViewModel { Label = x.Label, Url = x.Url }).ToList(),
                    ExternalLinks = g.Links.Where(x => x.LinkType == GameLinkType.External)
                        .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                        .Select(x => new GameLinkViewModel { Label = x.Label, Url = x.Url }).ToList(),
                    Images = g.Images.OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                        .Select(x => new GameImageViewModel { Id = x.Id, ImageUrl = x.ImageUrl }).ToList()
                })
                .AsSplitQuery()
                .FirstOrDefault();
        }

        public List<GameListItemViewModel> Search(GameSearchCriteria criteria, out int totalCount)
        {
            criteria ??= new GameSearchCriteria();

            var query = _context.Games.AsNoTracking();

            if (criteria.Approved.HasValue)
            {
                var approved = criteria.Approved.Value;
                query = query.Where(g => g.Approved == approved);
            }

            if (!string.IsNullOrWhiteSpace(criteria.Title))
            {
                var term = criteria.Title.Trim().ToLower();
                query = query.Where(g => g.Title.ToLower().Contains(term));
            }

            if (criteria.GenreId > 0)
            {
                query = query.Where(g => g.GameGenreMaps.Any(x => x.GameGenreId == criteria.GenreId));
            }

            if (criteria.PlatformId > 0)
            {
                query = query.Where(g => g.GamePlatforms.Any(x => x.PlatformId == criteria.PlatformId));
            }

            totalCount = query.Count();

            var pageSize = Math.Clamp(criteria.PageSize, 1, MaxPageSize);
            var pageNumber = Math.Max(criteria.PageNumber, 1);
            var skip = (int)Math.Min((long)(pageNumber - 1) * pageSize, int.MaxValue);

            return query
                .OrderBy(g => g.Title)
                .ThenBy(g => g.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(g => new GameListItemViewModel
                {
                    Id = g.Id,
                    Title = g.Title,
                    ReleaseDate = g.ReleaseDate,
                    CoverImageUrl = g.CoverImageUrl,
                    Approved = g.Approved,
                    LicenseType = g.LicenseType,
                    UpdatedAt = g.UpdatedAt,
                    AverageRating = g.Reviews.Average(r => (double?)r.Rating),
                    ReviewCount = g.Reviews.Count,
                    Genres = g.GameGenreMaps.OrderBy(x => x.GameGenre.Name).Select(x => x.GameGenre.Name).ToList(),
                    Platforms = g.GamePlatforms.OrderBy(x => x.Platform.Name).Select(x => x.Platform.Name).ToList()
                })
                .AsSplitQuery()
                .ToList();
        }

        public void Add(Game game, IEnumerable<int> genreIds, IEnumerable<int> platformIds)
        {
            Clean(game);
            game.CreatedAt = DateTime.UtcNow;
            game.UpdatedAt = null;
            game.GameGenreMaps = ExistingGenreIds(genreIds).Select(id => new GameGenreMap { GameGenreId = id }).ToList();
            game.GamePlatforms = ExistingPlatformIds(platformIds).Select(id => new GamePlatform { PlatformId = id }).ToList();
            game.Links = CleanLinks(game.Links);
            game.Images = game.Images.Select((x, i) => new GameImage { ImageUrl = x.ImageUrl, SortOrder = i }).ToList();

            _context.Games.Add(game);
            _context.SaveChanges();
        }

        public bool Update(Game game, IEnumerable<int> genreIds, IEnumerable<int> platformIds)
        {
            var existing = Get(game.Id);
            if (existing == null)
            {
                return false;
            }

            Clean(game);
            existing.Title = game.Title;
            existing.Description = game.Description;
            existing.ReleaseDate = game.ReleaseDate;
            existing.CoverImageUrl = game.CoverImageUrl;
            existing.Approved = game.Approved;
            existing.LicenseType = game.LicenseType;
            existing.UpdatedAt = DateTime.UtcNow;

            ReplaceLinks(existing, CleanLinks(game.Links));
            ReplaceImages(existing, game.Images.Select(x => x.ImageUrl).ToList());

            var selectedGenres = ExistingGenreIds(genreIds);
            foreach (var link in existing.GameGenreMaps.Where(x => !selectedGenres.Contains(x.GameGenreId)).ToList())
            {
                existing.GameGenreMaps.Remove(link);
                _context.GameGenreMaps.Remove(link);
            }
            foreach (var genreId in selectedGenres.Where(id => existing.GameGenreMaps.All(x => x.GameGenreId != id)))
            {
                existing.GameGenreMaps.Add(new GameGenreMap { GameId = existing.Id, GameGenreId = genreId });
            }

            var selectedPlatforms = ExistingPlatformIds(platformIds);
            foreach (var link in existing.GamePlatforms.Where(x => !selectedPlatforms.Contains(x.PlatformId)).ToList())
            {
                existing.GamePlatforms.Remove(link);
                _context.GamePlatforms.Remove(link);
            }
            foreach (var platformId in selectedPlatforms.Where(id => existing.GamePlatforms.All(x => x.PlatformId != id)))
            {
                existing.GamePlatforms.Add(new GamePlatform { GameId = existing.Id, PlatformId = platformId });
            }

            _context.SaveChanges();
            return true;
        }

        public GameApproveResult Approve(int id, long revision)
        {
            var game = _context.Games.Find(id);
            if (game == null)
            {
                return GameApproveResult.NotFound;
            }

            if (game.Revision != revision)
            {
                return GameApproveResult.Changed;
            }

            game.Approved = true;
            game.UpdatedAt = DateTime.UtcNow;
            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.Entry(game).State = EntityState.Detached;
                return GameApproveResult.Changed;
            }

            return GameApproveResult.Approved;
        }

        public bool Delete(int id)
        {
            var game = Get(id);
            if (game == null)
            {
                return false;
            }

            // The database cascades these too; removing them here keeps tracked state consistent.
            _context.Reviews.RemoveRange(_context.Reviews.Where(r => r.GameId == id));
            _context.GameGenreMaps.RemoveRange(game.GameGenreMaps);
            _context.GamePlatforms.RemoveRange(game.GamePlatforms);
            _context.GameLinks.RemoveRange(game.Links);
            _context.GameImages.RemoveRange(game.Images);
            _context.Games.Remove(game);
            _context.SaveChanges();
            return true;
        }

        private static void Clean(Game game)
        {
            game.Title = GameText.Clean(game.Title);
            game.Description = GameText.Clean(game.Description);
        }

        private static List<GameLink> CleanLinks(IEnumerable<GameLink> links)
        {
            return links
                .Where(x => GameLink.IsValidUrl(x.Url))
                .Select((x, i) =>
                {
                    var label = GameText.Clean(x.Label);
                    return new GameLink
                    {
                        LinkType = x.LinkType,
                        Label = label.Length == 0 ? null : label[..Math.Min(label.Length, GameLink.MaxLabelLength)],
                        Url = x.Url.Trim(),
                        SortOrder = i
                    };
                })
                .ToList();
        }

        private void ReplaceLinks(Game existing, List<GameLink> links)
        {
            _context.GameLinks.RemoveRange(existing.Links);
            existing.Links.Clear();
            foreach (var link in links)
            {
                existing.Links.Add(link);
            }
        }

        private void ReplaceImages(Game existing, List<string> imageUrls)
        {
            foreach (var image in existing.Images.Where(x => !imageUrls.Contains(x.ImageUrl)).ToList())
            {
                existing.Images.Remove(image);
                _context.GameImages.Remove(image);
            }

            for (var i = 0; i < imageUrls.Count; i++)
            {
                var image = existing.Images.FirstOrDefault(x => x.ImageUrl == imageUrls[i]);
                if (image == null)
                {
                    existing.Images.Add(new GameImage { ImageUrl = imageUrls[i], SortOrder = i });
                }
                else
                {
                    image.SortOrder = i;
                }
            }
        }

        private List<int> ExistingGenreIds(IEnumerable<int> ids)
        {
            var requested = (ids ?? Enumerable.Empty<int>()).Distinct().ToList();
            return _context.GameGenres.Where(g => requested.Contains(g.Id)).Select(g => g.Id).ToList();
        }

        private List<int> ExistingPlatformIds(IEnumerable<int> ids)
        {
            var requested = (ids ?? Enumerable.Empty<int>()).Distinct().ToList();
            return _context.Platforms.Where(p => requested.Contains(p.Id)).Select(p => p.Id).ToList();
        }
    }
}
