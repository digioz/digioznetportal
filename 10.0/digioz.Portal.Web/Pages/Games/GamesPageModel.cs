using System.Security.Claims;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace digioz.Portal.Pages.Games
{
    public abstract class GamesPageModel : PageModel
    {
        private readonly IPluginService _pluginService;

        protected GamesPageModel(IPluginService pluginService)
        {
            _pluginService = pluginService;
        }

        public static bool IsAvailable(ClaimsPrincipal user, IPluginService pluginService)
        {
            // Administrators can preview the catalog before enabling the plugin.
            return user.IsInRole("Administrator") || pluginService.GetByName(Game.PluginName)?.IsEnabled == true;
        }

        public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            if (!IsAvailable(User, _pluginService))
            {
                context.Result = NotFound();
            }
        }
    }
}
