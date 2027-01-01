using System.Collections.Generic;
using System.Linq;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;

namespace digioz.Portal.Dal.Services
{
    public class PlatformService : IPlatformService
    {
        private readonly digiozPortalContext _context;

        public PlatformService(digiozPortalContext context)
        {
            _context = context;
        }

        public Platform Get(int id)
        {
            return _context.Platforms.Find(id);
        }

        public List<Platform> GetAll()
        {
            return _context.Platforms.OrderBy(p => p.Name).ToList();
        }

        public Dictionary<int, int> GetGameCounts()
        {
            return _context.GamePlatforms
                .GroupBy(x => x.PlatformId)
                .Select(x => new { x.Key, Count = x.Count() })
                .ToDictionary(x => x.Key, x => x.Count);
        }

        public bool NameExists(string name, int? excludeId = null)
        {
            var term = GameText.Clean(name).ToLower();
            return _context.Platforms.Any(p => p.Name.ToLower() == term && p.Id != excludeId);
        }

        public void Add(Platform platform)
        {
            platform.Name = GameText.Clean(platform.Name);
            _context.Platforms.Add(platform);
            _context.SaveChanges();
        }

        public bool Rename(int id, string name)
        {
            var platform = _context.Platforms.Find(id);
            if (platform == null)
            {
                return false;
            }

            platform.Name = GameText.Clean(name);
            _context.SaveChanges();
            return true;
        }

        public bool Delete(int id)
        {
            var platform = _context.Platforms.Find(id);
            if (platform == null)
            {
                return false;
            }

            _context.GamePlatforms.RemoveRange(_context.GamePlatforms.Where(x => x.PlatformId == id));
            _context.Platforms.Remove(platform);
            _context.SaveChanges();
            return true;
        }
    }
}
