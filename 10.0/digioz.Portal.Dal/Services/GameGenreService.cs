using System.Collections.Generic;
using System.Linq;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;

namespace digioz.Portal.Dal.Services
{
    public class GameGenreService : IGameGenreService
    {
        private readonly digiozPortalContext _context;

        public GameGenreService(digiozPortalContext context)
        {
            _context = context;
        }

        public GameGenre Get(int id)
        {
            return _context.GameGenres.Find(id);
        }

        public List<GameGenre> GetAll()
        {
            return _context.GameGenres.OrderBy(g => g.Name).ToList();
        }

        public Dictionary<int, int> GetGameCounts()
        {
            return _context.GameGenreMaps
                .GroupBy(x => x.GameGenreId)
                .Select(x => new { x.Key, Count = x.Count() })
                .ToDictionary(x => x.Key, x => x.Count);
        }

        public bool NameExists(string name, int? excludeId = null)
        {
            var term = GameText.Clean(name).ToLower();
            return _context.GameGenres.Any(g => g.Name.ToLower() == term && g.Id != excludeId);
        }

        public void Add(GameGenre genre)
        {
            genre.Name = GameText.Clean(genre.Name);
            _context.GameGenres.Add(genre);
            _context.SaveChanges();
        }

        public bool Rename(int id, string name)
        {
            var genre = _context.GameGenres.Find(id);
            if (genre == null)
            {
                return false;
            }

            genre.Name = GameText.Clean(name);
            _context.SaveChanges();
            return true;
        }

        public bool Delete(int id)
        {
            var genre = _context.GameGenres.Find(id);
            if (genre == null)
            {
                return false;
            }

            _context.GameGenreMaps.RemoveRange(_context.GameGenreMaps.Where(x => x.GameGenreId == id));
            _context.GameGenres.Remove(genre);
            _context.SaveChanges();
            return true;
        }
    }
}
