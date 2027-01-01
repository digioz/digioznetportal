using System.Collections.Generic;
using digioz.Portal.Bo;

namespace digioz.Portal.Dal.Services.Interfaces
{
    public interface IPlatformService
    {
        Platform Get(int id);
        List<Platform> GetAll();

        /// <summary>
        /// Returns the number of games using each platform, keyed by platform id. Unused platforms are omitted.
        /// </summary>
        Dictionary<int, int> GetGameCounts();

        bool NameExists(string name, int? excludeId = null);
        void Add(Platform platform);

        /// <returns>False if the platform does not exist.</returns>
        bool Rename(int id, string name);

        /// <returns>False if the platform does not exist.</returns>
        bool Delete(int id);
    }
}
