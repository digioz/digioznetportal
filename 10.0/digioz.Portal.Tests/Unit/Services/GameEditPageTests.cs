using System.Security.Claims;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Pages.Games;
using digioz.Portal.Utilities;
using digioz.Portal.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace digioz.Portal.Tests.Unit.Services
{
    [TestFixture]
    public class GameEditPageTests
    {
        private Mock<IGameService> _games = null!;
        private Game _game = null!;
        private Game _saved = null!;

        [SetUp]
        public void SetUp()
        {
            _game = new Game { Id = 7, Title = "Portal", ReleaseDate = new DateTime(2020, 1, 1), UserId = "owner", Approved = true };
            _games = new Mock<IGameService>();
            _games.Setup(x => x.Get(7)).Returns(_game);
            _games.Setup(x => x.Update(It.IsAny<Game>(), It.IsAny<IEnumerable<int>>(), It.IsAny<IEnumerable<int>>()))
                .Callback<Game, IEnumerable<int>, IEnumerable<int>>((game, _, _) => _saved = game)
                .Returns(true);
            _saved = null!;
        }

        [Test]
        public async Task Owner_CanEdit_AndSavingRequiresApprovalAgain()
        {
            var page = CreatePage("owner");

            page.OnGet().Should().BeOfType<PageResult>();
            page.Input.Title = "Portal 2";
            var result = await page.OnPostAsync();

            result.Should().BeOfType<RedirectToPageResult>().Which.PageName.Should().Be("/Games/Details");
            _saved.Title.Should().Be("Portal 2");
            _saved.Approved.Should().BeFalse();
        }

        [Test]
        public async Task FormLoadedBeforeAnotherChange_IsNotSaved()
        {
            var page = CreatePage("owner");
            page.OnGet();
            _game.UpdatedAt = DateTime.UtcNow;

            var result = await page.OnPostAsync();

            result.Should().BeOfType<PageResult>();
            page.ModelState.IsValid.Should().BeFalse();
            _saved.Should().BeNull();
        }

        [Test]
        public async Task OtherMember_CannotEdit()
        {
            var page = CreatePage("someone-else");

            page.OnGet().Should().BeOfType<ForbidResult>();
            (await page.OnPostAsync()).Should().BeOfType<ForbidResult>();
            _saved.Should().BeNull();
        }

        [Test]
        public void OtherMember_IsNotToldAboutPendingGame()
        {
            _game.Approved = false;

            CreatePage("someone-else").OnGet().Should().BeOfType<NotFoundResult>();
        }

        [Test]
        public void Member_CannotEditGameWithoutOwner()
        {
            _game.UserId = null;

            CreatePage("").OnGet().Should().BeOfType<ForbidResult>();
        }

        [Test]
        public void Administrator_IsSentToAdminEditor()
        {
            var result = CreatePage("admin", "Administrator").OnGet();

            var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
            redirect.PageName.Should().Be("/Game/Edit");
            redirect.RouteValues!["area"].Should().Be("Admin");
        }

        private EditModel CreatePage(string userId, string? role = null)
        {
            var claims = new List<Claim> { new(ClaimTypes.Name, "user@example.com") };
            if (role != null)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var userHelper = new Mock<IUserHelper>();
            userHelper.Setup(x => x.GetUserIdByEmail("user@example.com")).Returns(userId);

            var genres = new Mock<IGameGenreService>();
            genres.Setup(x => x.GetAll()).Returns(new List<GameGenre>());
            var platforms = new Mock<IPlatformService>();
            platforms.Setup(x => x.GetAll()).Returns(new List<Platform>());

            var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) };

            return new EditModel(_games.Object, genres.Object, platforms.Object, Mock.Of<IGameImageStorage>(),
                userHelper.Object, Mock.Of<IPluginService>(), Mock.Of<ILogger<EditModel>>())
            {
                Id = 7,
                PageContext = new PageContext { HttpContext = httpContext },
                TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
            };
        }
    }
}
