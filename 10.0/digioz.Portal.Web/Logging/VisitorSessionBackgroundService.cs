using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace digioz.Portal.Web.Logging
{
    public sealed class VisitorSessionBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly VisitorSessionQueue _queue;
        private readonly ILogger<VisitorSessionBackgroundService> _logger;

        public VisitorSessionBackgroundService(IServiceScopeFactory scopeFactory, VisitorSessionQueue queue,
            ILogger<VisitorSessionBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _queue = queue;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var reader = _queue.Reader;
            var buffer = new List<VisitorSession>(256);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (!await reader.WaitToReadAsync(stoppingToken).ConfigureAwait(false)) break;

                    buffer.Clear();
                    while (buffer.Count < 256 && reader.TryRead(out var item))
                        buffer.Add(item);

                    if (buffer.Count == 0) continue;

                    using var scope = _scopeFactory.CreateScope();
                    scope.ServiceProvider.GetRequiredService<IVisitorSessionService>().UpsertRange(buffer);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // shutdown
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to save visitor sessions");
                    await Task.Delay(500, stoppingToken);
                }
            }
        }
    }
}
