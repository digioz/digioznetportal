using NUnit.Framework;
using FluentAssertions;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Web.Pages.Shared.Components.LeftMenu;
using digioz.Portal.Web.Pages.Shared.Components.TopMenu;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace digioz.Portal.Tests.Unit.Services
{
    [TestFixture]
    [Category("Unit")]
    [Category("Games")]
    public class GamesPluginMenuTests
    {
        private MemoryCache _cache;
        private Mock<IMenuService> _menus;
        private Mock<IPluginService> _plugins;

        [SetUp]
        public void Setup()
        {
            _cache = new MemoryCache(new MemoryCacheOptions());
            _plugins = new Mock<IPluginService>();
            _menus = new Mock<IMenuService>();
            _menus.Setup(x => x.GetAll()).Returns(new List<Menu>
            {
                new() { Name = "Home", Location = "LeftMenu", Controller = "Home", Visible = true },
                new() { Name = "Games", Location = "LeftMenu", Controller = "Games", Visible = true },
                new() { Name = "Home", Location = "TopMenu", Controller = "Home", Visible = true },
                new() { Name = "Games", Location = "TopMenu", Controller = "Games", Visible = true }
            });
        }

        [TearDown]
        public void TearDown()
        {
            _cache.Dispose();
        }

        private void SetPlugin(bool? enabled)
        {
            _plugins.Setup(x => x.GetByName(Game.PluginName))
                .Returns(enabled == null ? null! : new Plugin { Name = Game.PluginName, IsEnabled = enabled.Value });
        }

        private static ViewComponentContext CreateContext() => new()
        {
            ViewContext = new ViewContext { HttpContext = new DefaultHttpContext() }
        };

        private static List<string> Names(object result) =>
            ((List<Menu>)((ViewViewComponentResult)result).ViewData!.Model!).Select(x => x.Name).ToList();

        private async Task<List<string>> InvokeLeftMenu()
        {
            var component = new LeftMenuViewComponent(_menus.Object, _cache, _plugins.Object) { ViewComponentContext = CreateContext() };
            return Names(await component.InvokeAsync());
        }

        private async Task<List<string>> InvokeTopMenu()
        {
            var component = new TopMenuViewComponent(_menus.Object, _cache, _plugins.Object) { ViewComponentContext = CreateContext() };
            return Names(await component.InvokeAsync());
        }

        [TestCase(null)]
        [TestCase(false)]
        public async Task Menus_HideGames_WhenPluginIsMissingOrDisabled(bool? enabled)
        {
            SetPlugin(enabled);

            (await InvokeLeftMenu()).Should().Equal("Home");
            (await InvokeTopMenu()).Should().Equal("Home");
        }

        [Test]
        public async Task Menus_ShowGames_AsSoonAsPluginIsEnabled()
        {
            SetPlugin(false);
            await InvokeLeftMenu();
            await InvokeTopMenu();

            SetPlugin(true);

            (await InvokeLeftMenu()).Should().Equal("Home", "Games");
            (await InvokeTopMenu()).Should().Equal("Home", "Games");
        }
    }
}
