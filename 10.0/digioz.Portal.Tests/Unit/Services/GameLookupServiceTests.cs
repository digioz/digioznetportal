using NUnit.Framework;
using FluentAssertions;
using digioz.Portal.Dal;
using digioz.Portal.Dal.Services;
using digioz.Portal.Bo;
using digioz.Portal.Tests.Helpers;
using System.Linq;

namespace digioz.Portal.Tests.Unit.Services
{
    [TestFixture]
    [Category("Unit")]
    [Category("Services")]
    [Category("Games")]
    public class GameLookupServiceTests
    {
        private digiozPortalContext _context;
        private GameGenreService _genres;
        private PlatformService _platforms;

        [SetUp]
        public void Setup()
        {
            _context = TestDataHelper.CreateInMemoryContext();
            _genres = new GameGenreService(_context);
            _platforms = new PlatformService(_context);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        [Test]
        public void Genre_NameExists_IgnoresCaseAndTheExcludedRow()
        {
            var genre = new GameGenre { Name = " Puzzle " };
            _genres.Add(genre);

            _genres.NameExists("PUZZLE").Should().BeTrue();
            _genres.NameExists("puzzle", genre.Id).Should().BeFalse();
        }

        [Test]
        public void Genre_Delete_RemovesGameLinks()
        {
            var genre = new GameGenre { Name = "Puzzle" };
            _genres.Add(genre);
            _context.GameGenreMaps.Add(new GameGenreMap { GameId = 1, GameGenreId = genre.Id });
            _context.SaveChanges();
            _genres.GetGameCounts()[genre.Id].Should().Be(1);

            _genres.Delete(genre.Id).Should().BeTrue();

            _context.GameGenres.Should().BeEmpty();
            _context.GameGenreMaps.Should().BeEmpty();
        }

        [Test]
        public void Platform_RenameAndGetAll_SortsByName()
        {
            var first = new Platform { Name = "Atari" };
            _platforms.Add(first);
            _platforms.Add(new Platform { Name = "PC" });

            _platforms.Rename(first.Id, "Xbox").Should().BeTrue();
            _platforms.Rename(999, "Nothing").Should().BeFalse();

            _platforms.GetAll().Select(x => x.Name).Should().Equal("PC", "Xbox");
        }

        [Test]
        public void Platform_Delete_RemovesGameLinks()
        {
            var platform = new Platform { Name = "PC" };
            _platforms.Add(platform);
            _context.GamePlatforms.Add(new GamePlatform { GameId = 1, PlatformId = platform.Id });
            _context.SaveChanges();

            _platforms.Delete(platform.Id).Should().BeTrue();

            _context.Platforms.Should().BeEmpty();
            _context.GamePlatforms.Should().BeEmpty();
        }
    }
}
