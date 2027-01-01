using System;
using System.Collections.Generic;
using System.Linq;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace digioz.Portal.Dal.Services
{
    public class ReviewService : IReviewService
    {
        // Usernames are email addresses, so only the profile display name is ever shown.
        private const string AnonymousName = "Member";
        private const int MaxPageSize = 100;

        private readonly digiozPortalContext _context;

        public ReviewService(digiozPortalContext context)
        {
            _context = context;
        }

        public List<GameReviewViewModel> GetByGame(int gameId, int pageNumber, int pageSize)
        {
            var size = Math.Clamp(pageSize, 1, MaxPageSize);
            var skip = (int)Math.Min((long)(Math.Max(pageNumber, 1) - 1) * size, int.MaxValue);

            return Project(_context.Reviews.AsNoTracking()
                    .Where(r => r.GameId == gameId)
                    .OrderByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id)
                    .Skip(skip)
                    .Take(size))
                .ToList();
        }

        public Review GetUserReview(int gameId, string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return _context.Reviews.AsNoTracking().FirstOrDefault(r => r.GameId == gameId && r.UserId == userId);
        }

        public ReviewSaveResult Save(int gameId, string userId, int rating, string comment)
        {
            var text = GameText.Clean(comment);

            if (string.IsNullOrEmpty(userId)
                || rating < Review.MinRating || rating > Review.MaxRating
                || text.Length == 0 || text.Length > Review.MaxCommentLength)
            {
                return ReviewSaveResult.Invalid;
            }

            if (!_context.Games.Any(g => g.Id == gameId && g.Approved))
            {
                return ReviewSaveResult.GameNotFound;
            }

            var review = _context.Reviews.FirstOrDefault(r => r.GameId == gameId && r.UserId == userId);
            var result = ReviewSaveResult.Updated;

            if (review == null)
            {
                review = new Review { GameId = gameId, UserId = userId, CreatedAt = DateTime.UtcNow };
                _context.Reviews.Add(review);
                result = ReviewSaveResult.Created;
            }
            else
            {
                review.UpdatedAt = DateTime.UtcNow;
            }

            review.Rating = rating;
            review.Comment = text;
            _context.SaveChanges();
            return result;
        }

        public ReviewDeleteResult Delete(int reviewId, string userId, bool isModerator)
        {
            var review = _context.Reviews.Find(reviewId);
            if (review == null)
            {
                return ReviewDeleteResult.NotFound;
            }

            if (!isModerator && (string.IsNullOrEmpty(userId) || review.UserId != userId))
            {
                return ReviewDeleteResult.Forbidden;
            }

            _context.Reviews.Remove(review);
            _context.SaveChanges();
            return ReviewDeleteResult.Deleted;
        }

        public List<GameReviewViewModel> AdminSearch(string term, int skip, int take, out int totalCount)
        {
            var query = _context.Reviews.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(term))
            {
                var t = term.Trim().ToLower();
                query = query.Where(r => r.Game.Title.ToLower().Contains(t)
                    || (r.Comment != null && r.Comment.ToLower().Contains(t)));
            }

            totalCount = query.Count();

            return Project(query
                    .OrderByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id)
                    .Skip(Math.Max(skip, 0))
                    .Take(Math.Max(take, 0)))
                .ToList();
        }

        private IQueryable<GameReviewViewModel> Project(IQueryable<Review> reviews)
        {
            return reviews.Select(r => new GameReviewViewModel
            {
                Id = r.Id,
                GameId = r.GameId,
                GameTitle = r.Game.Title,
                UserId = r.UserId,
                ReviewerName = _context.Profiles
                    .Where(p => p.UserId == r.UserId && p.DisplayName != null && p.DisplayName != "")
                    .Select(p => p.DisplayName)
                    .FirstOrDefault() ?? AnonymousName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt
            });
        }
    }
}
