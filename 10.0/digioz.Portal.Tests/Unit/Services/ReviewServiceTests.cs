using NUnit.Framework;
using FluentAssertions;
using digioz.Portal.Dal;
using digioz.Portal.Dal.Services;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Bo;
using digioz.Portal.Tests.Helpers;
using System;
using System.Linq;

namespace digioz.Portal.Tests.Unit.Services
{
    [TestFixture]
    [Category("Unit")]
    [Category("Services")]
    [Category("Games")]
    public class ReviewServiceTests
    {
        private const int GameId = 1;

        private digiozPortalContext _context;
        private ReviewService _service;

        [SetUp]
        public void Setup()
        {
            _context = TestDataHelper.CreateInMemoryContext();
            _service = new ReviewService(_context);

            _context.Games.Add(new Game { Id = GameId, Title = "Portal", ReleaseDate = new DateTime(2020, 1, 1), Approved = true });
            _context.SaveChanges();
        }

        [Test]
        public void Save_PendingGame_IsNotReviewable()
        {
            _context.Games.Add(new Game { Id = 2, Title = "Waiting", ReleaseDate = new DateTime(2020, 1, 1) });
            _context.SaveChanges();

            _service.Save(2, "u1", 5, "Great").Should().Be(ReviewSaveResult.GameNotFound);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        [Test]
        public void Save_SecondReviewByUser_UpdatesTheFirst()
        {
            _service.Save(GameId, "u1", 4, "Good").Should().Be(ReviewSaveResult.Created);
            _service.Save(GameId, "u1", 2, "Changed my mind").Should().Be(ReviewSaveResult.Updated);

            var review = _context.Reviews.Single();
            review.Rating.Should().Be(2);
            review.Comment.Should().Be("Changed my mind");
            review.UpdatedAt.Should().NotBeNull();
        }

        [TestCase(0, "Fine")]
        [TestCase(6, "Fine")]
        [TestCase(3, "")]
        [TestCase(3, "   ")]
        [TestCase(3, "<script>alert(1)</script>")]
        public void Save_InvalidInput_IsRejected(int rating, string comment)
        {
            _service.Save(GameId, "u1", rating, comment).Should().Be(ReviewSaveResult.Invalid);

            _context.Reviews.Should().BeEmpty();
        }

        [Test]
        public void Save_CommentOverLimit_IsRejected()
        {
            var comment = new string('a', Review.MaxCommentLength + 1);

            _service.Save(GameId, "u1", 3, comment).Should().Be(ReviewSaveResult.Invalid);
        }

        [Test]
        public void Save_UnknownGame_ReturnsGameNotFound()
        {
            _service.Save(99, "u1", 3, "Fine").Should().Be(ReviewSaveResult.GameNotFound);
        }

        [Test]
        public void Delete_ByAnotherUser_IsForbidden()
        {
            _service.Save(GameId, "u1", 4, "Good");
            var id = _context.Reviews.Single().Id;

            _service.Delete(id, "u2", isModerator: false).Should().Be(ReviewDeleteResult.Forbidden);

            _context.Reviews.Should().HaveCount(1);
        }

        [TestCase("u1", false)]
        [TestCase("admin", true)]
        public void Delete_ByOwnerOrModerator_RemovesReview(string userId, bool isModerator)
        {
            _service.Save(GameId, "u1", 4, "Good");
            var id = _context.Reviews.Single().Id;

            _service.Delete(id, userId, isModerator).Should().Be(ReviewDeleteResult.Deleted);

            _context.Reviews.Should().BeEmpty();
        }

        [Test]
        public void GetByGame_UsesDisplayNameAndNeverTheAccountName()
        {
            _context.Profiles.Add(new Profile { UserId = "u1", DisplayName = "Player One", Email = "one@example.com" });
            _context.SaveChanges();
            _service.Save(GameId, "u1", 4, "Good");
            _service.Save(GameId, "u2", 3, "Okay");

            var names = _service.GetByGame(GameId, 1, 10).ToDictionary(x => x.UserId, x => x.ReviewerName);

            names["u1"].Should().Be("Player One");
            names["u2"].Should().Be("Member");
        }

        [Test]
        public void GetByGame_ReturnsOnePageNewestFirst()
        {
            for (var i = 1; i <= 3; i++)
            {
                _context.Reviews.Add(new Review { GameId = GameId, UserId = $"u{i}", Rating = i, CreatedAt = new DateTime(2020, 1, i) });
            }
            _context.SaveChanges();

            _service.GetByGame(GameId, 1, 2).Select(x => x.UserId).Should().Equal("u3", "u2");
            _service.GetByGame(GameId, 2, 2).Select(x => x.UserId).Should().Equal("u1");
            _service.GetByGame(GameId, int.MaxValue, 2).Should().BeEmpty();
        }

        [Test]
        public void AdminSearch_MatchesCommentAndPages()
        {
            _service.Save(GameId, "u1", 1, "Spam offer");
            _service.Save(GameId, "u2", 5, "Loved it");
            _service.Save(GameId, "u3", 1, "More SPAM");

            var results = _service.AdminSearch("spam", 0, 1, out var total);

            total.Should().Be(2);
            results.Should().HaveCount(1);
            results[0].GameTitle.Should().Be("Portal");
        }
    }
}
