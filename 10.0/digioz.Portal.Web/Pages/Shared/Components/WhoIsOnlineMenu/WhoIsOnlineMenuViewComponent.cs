using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Collections.Generic;
using digioz.Portal.Bo;
using digioz.Portal.Bo.ViewModels;
using digioz.Portal.Utilities;

namespace digioz.Portal.Web.Pages.Shared.Components.WhoIsOnlineMenu
{
    public class WhoIsOnlineMenuViewComponent : ViewComponent
    {
        private readonly IPluginService _pluginService;
        private readonly IVisitorSessionService _visitorSessionService;
        private readonly IVisitorInfoService _visitorInfoService;
        private readonly IProfileService _profileService;
        private readonly IMemoryCache _cache;
        private readonly ILogger<WhoIsOnlineMenuViewComponent> _logger;
        private const string CacheKey = "WhoIsOnlineMenu";
        private const string LastGoodCacheKey = "WhoIsOnlineMenu.LastGood";
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan FailureCacheDuration = TimeSpan.FromSeconds(30);
        // Older results would no longer describe who is online
        private static readonly TimeSpan LastGoodDuration = TimeSpan.FromMinutes(15);
        private static readonly SemaphoreSlim RefreshLock = new(1, 1);

        public WhoIsOnlineMenuViewComponent(IPluginService pluginService, 
                                            IVisitorSessionService visitorSessionService,
                                            IVisitorInfoService visitorInfoService,
                                            IProfileService profileService,
                                            IMemoryCache cache,
                                            ILogger<WhoIsOnlineMenuViewComponent> logger)
        {
            _pluginService = pluginService;
            _visitorSessionService = visitorSessionService;
            _visitorInfoService = visitorInfoService;
            _profileService = profileService;
            _cache = cache;
            _logger = logger;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (!_cache.TryGetValue(CacheKey, out WhoIsOnlineViewModel? whoisOnline) || whoisOnline == null)
            {
                // Only one request rebuilds an expired entry; the others wait for its result
                await RefreshLock.WaitAsync(HttpContext.RequestAborted);
                try
                {
                    if (!_cache.TryGetValue(CacheKey, out whoisOnline) || whoisOnline == null)
                    {
                        whoisOnline = Refresh();
                    }
                }
                finally
                {
                    RefreshLock.Release();
                }
            }
            return View(whoisOnline);
        }

        private WhoIsOnlineViewModel Refresh()
        {
            try
            {
                var model = BuildViewModel();
                _cache.Set(CacheKey, model, CacheDuration);
                _cache.Set(LastGoodCacheKey, model, LastGoodDuration);
                return model;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to refresh the Who Is Online widget");

                // Cached so that waiting requests do not repeat the failing queries one after another
                var fallback = _cache.Get<WhoIsOnlineViewModel>(LastGoodCacheKey) ?? new WhoIsOnlineViewModel();
                _cache.Set(CacheKey, fallback, FailureCacheDuration);
                return fallback;
            }
        }

        private WhoIsOnlineViewModel BuildViewModel()
        {
            var whoisOnline = new WhoIsOnlineViewModel();

            var configWhoIsOnline = _pluginService.GetAll().Where(x => x.Name == "WhoIsOnline").SingleOrDefault();
            if (configWhoIsOnline == null || !configWhoIsOnline.IsEnabled)
                return whoisOnline;

            // VisitorSession stores local time, VisitorInfo stores UTC
            var sessionsSince = DateTime.Now.AddMinutes(-15);
            var visitorCount = _visitorSessionService.CountActiveSince(sessionsSince);
            var usernames = _visitorSessionService.GetActiveUsernamesSince(sessionsSince);

            // Load profiles for all registered visitors in a single query
            // (VisitorSession.Username contains the email)
            var profilesByEmail = _profileService
                .GetByEmails(usernames)
                .GroupBy(p => p.Email)
                .ToDictionary(g => g.Key, g => g.First());

            var registeredVisitors = new List<VisitorSession>();
            foreach (var username in usernames)
            {
                profilesByEmail.TryGetValue(username, out var profile);
                registeredVisitors.Add(new VisitorSession { Username = username, Profile = profile });
            }

            // Get bot visitors from VisitorInfo table
            var botVisitors = _visitorInfoService.GetDistinctAgentsSince(DateTime.UtcNow.AddMinutes(-15))
                .Where(v => !string.IsNullOrEmpty(v.UserAgent) && BotHelper.IsBot(v.UserAgent))
                .Select(v => new
                {
                    IpAddress = v.IpAddress ?? "Unknown",
                    UserAgent = v.UserAgent ?? string.Empty,
                    BotName = BotHelper.ExtractBotName(v.UserAgent ?? string.Empty)
                })
                .GroupBy(v => v.BotName)
                .Select(g => new BotVisitorViewModel
                {
                    IpAddress = g.First().IpAddress,
                    UserAgent = g.First().UserAgent,
                    BotName = g.Key
                })
                .OrderBy(b => b.BotName)
                .ToList();

            whoisOnline.VisitorCount = visitorCount;
            whoisOnline.TotalOnlineCount = visitorCount + botVisitors.Count;
            whoisOnline.RegisteredVisitors = registeredVisitors;
            whoisOnline.Bots = botVisitors;
            whoisOnline.WhoIsOnlineEnabled = true;

            return whoisOnline;
        }
    }
}