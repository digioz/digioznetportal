using System.Collections.Generic;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;

namespace digioz.Portal.Dal.Services.Interfaces
{
    public interface IGameService
    {
        /// <summary>
        /// Gets a game including its genre, platform, link and image records.
        /// </summary>
        Game Get(int id);

        /// <summary>
        /// Returns the game whether or not it is approved; callers decide who may see it.
        /// </summary>
        GameDetailsViewModel GetDetails(int id);

        /// <summary>
        /// Returns one page of games matching the approval, title, genre and platform filters, ordered by title.
        /// </summary>
        List<GameListItemViewModel> Search(GameSearchCriteria criteria, out int totalCount);

        /// <summary>
        /// Adds a game with its <see cref="Game.Links"/> and <see cref="Game.Images"/>.
        /// </summary>
        void Add(Game game, IEnumerable<int> genreIds, IEnumerable<int> platformIds);

        /// <summary>
        /// Updates the editable fields of a game, replacing its links and images with those supplied.
        /// The creator and creation date are preserved.
        /// </summary>
        /// <returns>False if the game does not exist.</returns>
        bool Update(Game game, IEnumerable<int> genreIds, IEnumerable<int> platformIds);

        /// <returns>False if the game does not exist.</returns>
        bool Approve(int id);

        /// <returns>False if the game does not exist.</returns>
        bool Delete(int id);
    }
}
