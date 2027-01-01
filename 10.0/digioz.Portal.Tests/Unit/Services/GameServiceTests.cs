using NUnit.Framework;
using FluentAssertions;
using digioz.Portal.Dal;
using digioz.Portal.Dal.Services;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace digioz.Portal.Tests.Unit.Services
{
    [TestFixture]
    [Category("Unit")]
    [Category("Services")]
    [Category("Games")]
    public class GameServiceTests
    {
        private digiozPortalContext _context;
        private GameService _service;

        [SetUp]
        public void Setup()
        {
            _context = TestDataHelper.CreateInMemoryContext();
            _service = new GameService(_context);

            _context.GameGenres.AddRange(new GameGenre { Id = 1, Name = "Puzzle" }, new GameGenre { Id = 2, Name = "Action" });
            _context.Platforms.AddRange(new Platform { Id = 1, Name = "PC" }, new Platform { Id = 2, Name = "Switch" });
            _context.SaveChanges();
        }

        [TearDown]
        public void TearDown()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        private Game AddGame(string title, int[] genres = null, int[] platforms = null, bool approved = true)
        {
            var game = new Game { Title = title, ReleaseDate = new DateTime(2020, 1, 1), Approved = approved };
            _service.Add(game, genres, platforms);
            return game;
        }

        [Test]
        public void Add_StripsMarkupAndKeepsPlainTextUnencoded()
        {
            var game = new Game
            {
                Title = "Tom & Jerry<script>alert(1)</script>",
                Description = "  Cat & mouse  ",
                ReleaseDate = new DateTime(2020, 1, 1)
            };

            _service.Add(game, null, null);

            var stored = _service.Get(game.Id);
            stored.Title.Should().Be("Tom & Jerry");
            stored.Description.Should().Be("Cat & mouse");
            stored.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
            stored.UpdatedAt.Should().BeNull();
        }

        [Test]
        public void Add_IgnoresUnknownAndDuplicateLinkIds()
        {
            var game = AddGame("Portal", new[] { 1, 1, 99 }, new[] { 2, 42 });

            var stored = _service.Get(game.Id);
            stored.GameGenreMaps.Select(x => x.GameGenreId).Should().Equal(1);
            stored.GamePlatforms.Select(x => x.PlatformId).Should().Equal(2);
        }

        [Test]
        public void Update_ReplacesLinksAndSetsUpdatedAt()
        {
            var game = AddGame("Portal", new[] { 1 }, new[] { 1, 2 });

            var result = _service.Update(
                new Game { Id = game.Id, Title = "Portal 2", ReleaseDate = new DateTime(2011, 4, 19) },
                new[] { 2 },
                new[] { 2 });

            result.Should().BeTrue();
            var stored = _service.Get(game.Id);
            stored.Title.Should().Be("Portal 2");
            stored.UpdatedAt.Should().NotBeNull();
            stored.GameGenreMaps.Select(x => x.GameGenreId).Should().Equal(2);
            stored.GamePlatforms.Select(x => x.PlatformId).Should().Equal(2);
        }

        [Test]
        public void Update_MissingGame_ReturnsFalse()
        {
            var result = _service.Update(new Game { Id = 123, Title = "x" }, null, null);

            result.Should().BeFalse();
        }

        [Test]
        public void LicenseType_IsSavedUpdatedAndReturned()
        {
            var game = new Game
            {
                Title = "Portal",
                ReleaseDate = new DateTime(2020, 1, 1),
                Approved = true,
                LicenseType = GameLicenseType.Patreon
            };

            _service.Add(game, null, null);
            _service.GetDetails(game.Id).LicenseType.Should().Be(GameLicenseType.Patreon);

            _service.Update(
                new Game { Id = game.Id, Title = "Portal", ReleaseDate = game.ReleaseDate, Approved = true, LicenseType = GameLicenseType.OpenSource },
                null,
                null);

            _service.Get(game.Id).LicenseType.Should().Be(GameLicenseType.OpenSource);
            _service.Search(new GameSearchCriteria(), out _).Single().LicenseType.Should().Be(GameLicenseType.OpenSource);
        }

        [Test]
        public void Search_HidesPendingGamesByDefault()
        {
            AddGame("Listed");
            var pending = AddGame("Waiting", approved: false);

            _service.Search(new GameSearchCriteria(), out var publicTotal).Single().Title.Should().Be("Listed");
            _service.Search(new GameSearchCriteria { Approved = false }, out _).Single().Title.Should().Be("Waiting");
            _service.Search(new GameSearchCriteria { Approved = null }, out var adminTotal);
            publicTotal.Should().Be(1);
            adminTotal.Should().Be(2);

            _service.Approve(pending.Id, pending.Revision).Should().Be(GameApproveResult.Approved);

            _service.Search(new GameSearchCriteria(), out var afterApproval);
            afterApproval.Should().Be(2);
        }

        [Test]
        public void Approve_ListingChangedSinceItWasShown_IsRefused()
        {
            var game = AddGame("Portal", approved: false);
            var shown = _service.GetDetails(game.Id).Revision;
            _service.Update(new Game { Id = game.Id, Title = "Changed", ReleaseDate = game.ReleaseDate }, null, null);

            _service.Approve(game.Id, shown).Should().Be(GameApproveResult.Changed);
            _service.Get(game.Id).Approved.Should().BeFalse();

            var current = _service.Search(new GameSearchCriteria { Approved = false }, out _).Single().Revision;
            _service.Approve(game.Id, current).Should().Be(GameApproveResult.Approved);
        }

        [Test]
        public void Approve_ChangeSavedWhileApproving_IsRefused()
        {
            var options = new DbContextOptionsBuilder<digiozPortalContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            using var approverContext = new digiozPortalContext(options);
            using var ownerContext = new digiozPortalContext(options);
            var approver = new GameService(approverContext);
            var game = new Game { Title = "Portal", ReleaseDate = new DateTime(2020, 1, 1) };
            approver.Add(game, null, null);
            new GameService(ownerContext).Update(
                new Game { Id = game.Id, Title = "Changed", ReleaseDate = game.ReleaseDate }, null, null);

            // The approver's context still holds the game as first read, so only the database can tell.
            approver.Approve(game.Id, 0).Should().Be(GameApproveResult.Changed);

            approver.GetDetails(game.Id).Approved.Should().BeFalse();
        }

        [Test]
        public void Approve_MissingGame_ReturnsNotFound()
        {
            _service.Approve(123, 0).Should().Be(GameApproveResult.NotFound);
        }

        [Test]
        public void Add_StoresOnlySafeLinksSplitByType()
        {
            var game = new Game
            {
                Title = "Portal",
                ReleaseDate = new DateTime(2020, 1, 1),
                Links =
                {
                    new GameLink { LinkType = GameLinkType.Download, Label = "Windows", Url = " https://example.com/file.zip " },
                    new GameLink { LinkType = GameLinkType.Download, Label = "Bad", Url = "javascript:alert(1)" },
                    new GameLink { LinkType = GameLinkType.Download, Label = "Mac & Linux<script>x</script>", Url = "http://example.com/mac.dmg" },
                    new GameLink { LinkType = GameLinkType.External, Url = "https://example.org" }
                }
            };

            _service.Add(game, null, null);

            var details = _service.GetDetails(game.Id);
            details.Downloads.Select(x => (x.Label, x.Url)).Should().Equal(
                ("Windows", "https://example.com/file.zip"),
                ("Mac & Linux", "http://example.com/mac.dmg"));
            details.ExternalLinks.Single().Label.Should().BeNull();
        }

        [Test]
        public void Update_ReplacesLinksAndKeepsChosenImages()
        {
            var game = new Game
            {
                Title = "Portal",
                ReleaseDate = new DateTime(2020, 1, 1),
                Links = { new GameLink { Label = "Old", Url = "https://example.com/old" } },
                Images = { new GameImage { ImageUrl = "/uploads/games/a.png" }, new GameImage { ImageUrl = "/uploads/games/b.png" } }
            };
            _service.Add(game, null, null);
            var keptId = _service.Get(game.Id).Images.Single(x => x.ImageUrl.EndsWith("b.png")).Id;

            _service.Update(new Game
            {
                Id = game.Id,
                Title = "Portal",
                Approved = true,
                Links = { new GameLink { Label = "New", Url = "https://example.com/new" } },
                Images = { new GameImage { ImageUrl = "/uploads/games/b.png" }, new GameImage { ImageUrl = "/uploads/games/c.png" } }
            }, null, null);

            var details = _service.GetDetails(game.Id);
            details.Approved.Should().BeTrue();
            details.Downloads.Single().Label.Should().Be("New");
            details.Images.Select(x => x.ImageUrl).Should().Equal("/uploads/games/b.png", "/uploads/games/c.png");
            details.Images[0].Id.Should().Be(keptId);
            _context.GameLinks.Should().ContainSingle();
            _context.GameImages.Should().HaveCount(2);
        }

        [TestCase("https://example.com/file.zip", true)]
        [TestCase("http://example.com:8080/a?b=1", true)]
        [TestCase("javascript:alert(1)", false)]
        [TestCase("data:text/html,x", false)]
        [TestCase("ftp://example.com/a", false)]
        [TestCase("/relative", false)]
        [TestCase("example.com", false)]
        [TestCase("", false)]
        public void IsValidUrl_AllowsOnlyAbsoluteWebAddresses(string url, bool expected)
        {
            GameLink.IsValidUrl(url).Should().Be(expected);
        }

        [Test]
        public void Delete_RemovesGameLinksAndReviews()
        {
            var game = AddGame("Portal", new[] { 1 }, new[] { 1 });
            _context.Reviews.Add(new Review { GameId = game.Id, UserId = "u1", Rating = 5 });
            _context.SaveChanges();

            _service.Delete(game.Id).Should().BeTrue();

            _context.Games.Should().BeEmpty();
            _context.GameGenreMaps.Should().BeEmpty();
            _context.GamePlatforms.Should().BeEmpty();
            _context.Reviews.Should().BeEmpty();
        }

        [Test]
        public void Search_FiltersByTitleIgnoringCase()
        {
            AddGame("Portal");
            AddGame("Hades");

            var results = _service.Search(new GameSearchCriteria { Title = "  PORT " }, out var total);

            total.Should().Be(1);
            results.Single().Title.Should().Be("Portal");
        }

        [Test]
        public void Search_CombinesGenreAndPlatformFilters()
        {
            AddGame("Match", new[] { 1 }, new[] { 2 });
            AddGame("Wrong platform", new[] { 1 }, new[] { 1 });
            AddGame("Wrong genre", new[] { 2 }, new[] { 2 });

            var results = _service.Search(new GameSearchCriteria { GenreId = 1, PlatformId = 2 }, out var total);

            total.Should().Be(1);
            results.Single().Title.Should().Be("Match");
        }

        [Test]
        public void Search_PagesByTitleAndReportsFullCount()
        {
            foreach (var title in new[] { "E", "C", "A", "D", "B" })
            {
                AddGame(title);
            }

            var results = _service.Search(new GameSearchCriteria { PageNumber = 2, PageSize = 2 }, out var total);

            total.Should().Be(5);
            results.Select(x => x.Title).Should().Equal("C", "D");
        }

        [Test]
        public void GetDetails_ReturnsSortedNamesAndAverageRating()
        {
            var game = AddGame("Portal", new[] { 1, 2 }, new[] { 2, 1 });
            _context.Reviews.AddRange(
                new Review { GameId = game.Id, UserId = "u1", Rating = 5 },
                new Review { GameId = game.Id, UserId = "u2", Rating = 2 });
            _context.SaveChanges();

            var details = _service.GetDetails(game.Id);

            details.Genres.Should().Equal("Action", "Puzzle");
            details.Platforms.Should().Equal("PC", "Switch");
            details.ReviewCount.Should().Be(2);
            details.AverageRating.Should().Be(3.5);
        }

        [Test]
        public void GetDetails_WithoutReviews_HasNoAverage()
        {
            var game = AddGame("Portal");

            _service.GetDetails(game.Id).AverageRating.Should().BeNull();
        }
    }
}
