using System.Collections.Generic;
using System.Linq;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;

namespace digioz.Portal.Dal.Services
{
    public class GenreService : IGenreService
    {
        private readonly digiozPortalContext _context;

        public GenreService(digiozPortalContext context)
        {
            _context = context;
        }

        public Genre Get(int id)
        {
            return _context.Genres.Find(id);
        }

        public List<Genre> GetAll()
        {
            return _context.Genres.OrderBy(g => g.Name).ToList();
        }

        public Dictionary<int, int> GetGameCounts()
        {
            return _context.GameGenres
                .GroupBy(x => x.GenreId)
                .Select(x => new { x.Key, Count = x.Count() })
                .ToDictionary(x => x.Key, x => x.Count);
        }

        public bool NameExists(string name, int? excludeId = null)
        {
            var term = GameText.Clean(name).ToLower();
            return _context.Genres.Any(g => g.Name.ToLower() == term && g.Id != excludeId);
        }

        public void Add(Genre genre)
        {
            genre.Name = GameText.Clean(genre.Name);
            _context.Genres.Add(genre);
            _context.SaveChanges();
        }

        public bool Rename(int id, string name)
        {
            var genre = _context.Genres.Find(id);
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
            var genre = _context.Genres.Find(id);
            if (genre == null)
            {
                return false;
            }

            _context.GameGenres.RemoveRange(_context.GameGenres.Where(x => x.GenreId == id));
            _context.Genres.Remove(genre);
            _context.SaveChanges();
            return true;
        }
    }
}
