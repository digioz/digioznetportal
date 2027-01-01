using System.Collections.Generic;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;

namespace digioz.Portal.Dal.Services.Interfaces
{
    public enum ReviewSaveResult
    {
        Created,
        Updated,
        Invalid,
        GameNotFound
    }

    public enum ReviewDeleteResult
    {
        Deleted,
        NotFound,
        Forbidden
    }

    public interface IReviewService
    {
        /// <summary>
        /// Returns one page of a game's reviews, newest first.
        /// </summary>
        List<GameReviewViewModel> GetByGame(int gameId, int pageNumber, int pageSize);

        Review GetUserReview(int gameId, string userId);

        /// <summary>
        /// Creates the user's review for a game, or updates it if one already exists.
        /// </summary>
        ReviewSaveResult Save(int gameId, string userId, int rating, string comment);

        /// <summary>
        /// Deletes a review. Only its author or a moderator may delete it.
        /// </summary>
        ReviewDeleteResult Delete(int reviewId, string userId, bool isModerator);

        /// <summary>
        /// Returns reviews for moderation, newest first, optionally filtered by game title or comment text.
        /// </summary>
        List<GameReviewViewModel> AdminSearch(string term, int skip, int take, out int totalCount);
    }
}
