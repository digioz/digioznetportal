using System.Collections.Generic;
using digioz.Portal.Bo;

namespace digioz.Portal.Dal.Services.Interfaces
{
    public interface IGenreService
    {
        Genre Get(int id);
        List<Genre> GetAll();

        /// <summary>
        /// Returns the number of games using each genre, keyed by genre id. Unused genres are omitted.
        /// </summary>
        Dictionary<int, int> GetGameCounts();

        bool NameExists(string name, int? excludeId = null);
        void Add(Genre genre);

        /// <returns>False if the genre does not exist.</returns>
        bool Rename(int id, string name);

        /// <returns>False if the genre does not exist.</returns>
        bool Delete(int id);
    }
}
