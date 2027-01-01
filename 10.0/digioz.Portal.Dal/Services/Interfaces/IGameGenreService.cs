using System.Collections.Generic;
using digioz.Portal.Bo;

namespace digioz.Portal.Dal.Services.Interfaces
{
    public interface IGameGenreService
    {
        GameGenre Get(int id);
        List<GameGenre> GetAll();

        /// <summary>
        /// Returns the number of games using each genre, keyed by genre id. Unused genres are omitted.
        /// </summary>
        Dictionary<int, int> GetGameCounts();

        bool NameExists(string name, int? excludeId = null);
        void Add(GameGenre genre);

        /// <returns>False if the genre does not exist.</returns>
        bool Rename(int id, string name);

        /// <returns>False if the genre does not exist.</returns>
        bool Delete(int id);
    }
}
