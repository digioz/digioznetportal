using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using digioz.Portal.Bo;
using digioz.Portal.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace digioz.Portal.Web.Logging
{
    public sealed class VisitorLoggingPageFilter : IAsyncPageFilter
    {
        private const string HandlerItemKey = "__Visitor.Handler__";
        private readonly IVisitorInfoQueue _queue;
        private readonly VisitorSessionQueue _sessionQueue;

        public VisitorLoggingPageFilter(IVisitorInfoQueue queue, VisitorSessionQueue sessionQueue)
        {
            _queue = queue;
            _sessionQueue = sessionQueue;
        }

        public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)
        {
            var handlerName = context.HandlerMethod?.MethodInfo?.Name;
            context.HttpContext.Items[HandlerItemKey] = handlerName;
            return Task.CompletedTask;
        }

        public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
        {
            var http = context.HttpContext;
            
            // Force session to load and establish - write a value to ensure session cookie is set
            string? sessionId = null;
            if (http.Session != null)
            {
                await http.Session.LoadAsync();
                
                // Set a session value to force the session to be established and cookie to be sent
                if (string.IsNullOrEmpty(http.Session.GetString("_SessionEstablished")))
                {
                    http.Session.SetString("_SessionEstablished", "true");
                }
                
                sessionId = http.Session.Id;
            }

            var sw = Stopwatch.StartNew();
            var executedContext = await next();
            sw.Stop();

            var req = http.Request;
            var route = context.RouteData.Values;

            string? pagePath = null;
            string? area = null;
            string? handler = null;
            if (context.ActionDescriptor is PageActionDescriptor pad)
            {
                pagePath = pad.ViewEnginePath;
                area = pad.AreaName;
            }
            handler = (route.TryGetValue("handler", out var h) ? h?.ToString() : null) ?? http.Items[HandlerItemKey] as string;

            var (userId, userName, isAuth) = GetUser(http);
            var ip = GetClientIp(http);
            var referrer = req.Headers["Referer"].ToString();
            var userAgent = req.Headers["User-Agent"].ToString();
            var url = $"{req.Scheme}://{req.Host}{req.Path}{req.QueryString}";

            // Map to existing BO VisitorInfo fields
            var info = new VisitorInfo
            {
                Timestamp = DateTime.UtcNow,
                Host = req.Host.HasValue ? req.Host.Value : null,
                HostName = req.Host.Host,
                IpAddress = ip,
                Platform = CultureInfo.CurrentCulture?.Name,
                Referrer = referrer,
                Href = url,
                UserAgent = userAgent,
                UserLanguage = GetAcceptedLanguage(req),
                SessionId = sessionId
            };

            _queue.TryEnqueue(info);

            // Queue the VisitorSession update. Bots usually discard cookies, which would add a row per request.
            if (!string.IsNullOrEmpty(sessionId) && !BotHelper.IsBot(userAgent))
            {
                var now = DateTime.Now;
                _sessionQueue.TryEnqueue(new VisitorSession
                {
                    SessionId = sessionId,
                    IpAddress = ip,
                    PageUrl = url,
                    Username = Truncate(userName, 255),
                    DateCreated = now,
                    DateModified = now
                });
            }
        }

        private static string? Truncate(string? value, int maxLength)
            => value != null && value.Length > maxLength ? value.Substring(0, maxLength) : value;

        private static string? GetAcceptedLanguage(HttpRequest req)
        {
            var accept = req.Headers["Accept-Language"].ToString();
            if (string.IsNullOrWhiteSpace(accept)) return null;
            var first = accept.Split(',').FirstOrDefault();
            return string.IsNullOrWhiteSpace(first) ? null : first;
        }

        private static (string? id, string? name, bool isAuth) GetUser(HttpContext http)
        {
            var user = http.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                var id = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
                var name = user.Identity?.Name ?? user.FindFirstValue(ClaimTypes.Name);
                return (id, name, true);
            }
            return (null, null, false);
        }

        private static string? GetClientIp(HttpContext http)
        {
            if (http.Request.Headers.TryGetValue("X-Forwarded-For", out var xff) && !string.IsNullOrWhiteSpace(xff))
            {
                var first = xff.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
                // Client-supplied header: keep it within the column size
                if (!string.IsNullOrWhiteSpace(first)) return Truncate(first, 64);
            }
            return http.Connection.RemoteIpAddress?.ToString();
        }
    }
}
