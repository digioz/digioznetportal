using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Dal.Services.Interfaces;
using digioz.Portal.Web.Logging;
using digioz.Portal.Web.Pages.Shared.Components.WhoIsOnlineMenu;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace digioz.Portal.Tests.Unit.Services
{
    [TestFixture]
    public class VisitorBackgroundAndWidgetTests
    {
        private static VisitorSessionBackgroundService CreateSessionWriter(IVisitorSessionService service, VisitorSessionQueue queue)
        {
            var provider = new ServiceCollection().AddSingleton(service).BuildServiceProvider();
            return new VisitorSessionBackgroundService(provider.GetRequiredService<IServiceScopeFactory>(), queue,
                NullLogger<VisitorSessionBackgroundService>.Instance);
        }

        private static VisitorSessionQueue QueueWith(int count)
        {
            var queue = new VisitorSessionQueue();
            for (var i = 0; i < count; i++)
                queue.TryEnqueue(new VisitorSession { SessionId = i.ToString() });
            return queue;
        }

        [Test]
        public async Task SessionWriter_OnStop_SavesEverythingStillQueued()
        {
            var saved = new List<string>();
            var service = new Mock<IVisitorSessionService>();
            service.Setup(s => s.UpsertRange(It.IsAny<IEnumerable<VisitorSession>>()))
                .Callback<IEnumerable<VisitorSession>>(batch => saved.AddRange(batch.Select(v => v.SessionId)));
            var queue = QueueWith(600);

            await CreateSessionWriter(service.Object, queue).StopAsync(CancellationToken.None);

            saved.Should().HaveCount(600);
            queue.Reader.Count.Should().Be(0);
        }

        [Test]
        public async Task SessionWriter_OnStop_GivesUpAfterFailureOrShutdownTimeout()
        {
            var service = new Mock<IVisitorSessionService>();
            service.Setup(s => s.UpsertRange(It.IsAny<IEnumerable<VisitorSession>>()))
                .Throws(new InvalidOperationException("database unavailable"));

            await CreateSessionWriter(service.Object, QueueWith(600)).StopAsync(new CancellationToken(canceled: true));
            service.Verify(s => s.UpsertRange(It.IsAny<IEnumerable<VisitorSession>>()), Times.Never);

            await CreateSessionWriter(service.Object, QueueWith(600)).StopAsync(CancellationToken.None);
            service.Verify(s => s.UpsertRange(It.IsAny<IEnumerable<VisitorSession>>()), Times.Once);
        }

        private static WhoIsOnlineMenuViewComponent CreateWidget(IPluginService plugins, IMemoryCache cache)
        {
            var sessions = new Mock<IVisitorSessionService>();
            sessions.Setup(s => s.GetActiveUsernamesSince(It.IsAny<DateTime>())).Returns(new List<string>());
            var visitors = new Mock<IVisitorInfoService>();
            visitors.Setup(s => s.GetDistinctAgentsSince(It.IsAny<DateTime>())).Returns(new List<VisitorInfo>());
            var profiles = new Mock<IProfileService>();
            profiles.Setup(s => s.GetByEmails(It.IsAny<List<string>>())).Returns(new List<Profile>());

            return new WhoIsOnlineMenuViewComponent(plugins, sessions.Object, visitors.Object, profiles.Object, cache,
                NullLogger<WhoIsOnlineMenuViewComponent>.Instance)
            {
                ViewComponentContext = new ViewComponentContext
                {
                    ViewContext = new ViewContext
                    {
                        HttpContext = new DefaultHttpContext(),
                        ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
                    }
                }
            };
        }

        private static async Task<WhoIsOnlineViewModel> Invoke(WhoIsOnlineMenuViewComponent widget)
            => (WhoIsOnlineViewModel)((ViewViewComponentResult)await widget.InvokeAsync()).ViewData!.Model!;

        [Test]
        public async Task Widget_WhenRefreshFails_DoesNotQueryAgainForEveryRequest()
        {
            var plugins = new Mock<IPluginService>();
            plugins.Setup(s => s.GetAll()).Throws(new TimeoutException());
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var widget = CreateWidget(plugins.Object, cache);

            (await Invoke(widget)).WhoIsOnlineEnabled.Should().BeFalse();
            (await Invoke(widget)).WhoIsOnlineEnabled.Should().BeFalse();

            plugins.Verify(s => s.GetAll(), Times.Once);
        }

        [Test]
        public async Task Widget_WhenRefreshFails_KeepsShowingTheLastGoodResult()
        {
            var plugins = new Mock<IPluginService>();
            plugins.SetupSequence(s => s.GetAll())
                .Returns(new List<Plugin> { new() { Name = "WhoIsOnline", IsEnabled = true } })
                .Throws(new TimeoutException());
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var widget = CreateWidget(plugins.Object, cache);
            var first = await Invoke(widget);

            cache.Remove("WhoIsOnlineMenu"); // simulate expiry
            var second = await Invoke(widget);

            first.WhoIsOnlineEnabled.Should().BeTrue();
            second.Should().BeSameAs(first);
        }
    }
}
