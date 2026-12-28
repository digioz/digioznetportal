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

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (!await reader.WaitToReadAsync(stoppingToken).ConfigureAwait(false)) break;

                    if (!SaveBatch())
                        await Task.Delay(500, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // shutdown
                }
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            // Stops the consumer loop first, so the queue has a single reader while it is drained
            await base.StopAsync(cancellationToken);

            // Stops at the first failure so that an unavailable database does not delay shutdown
            while (!cancellationToken.IsCancellationRequested && _queue.Reader.Count > 0 && SaveBatch())
            {
            }
        }

        private bool SaveBatch()
        {
            var buffer = new List<VisitorSession>(256);
            while (buffer.Count < 256 && _queue.Reader.TryRead(out var item))
                buffer.Add(item);

            if (buffer.Count == 0) return true;

            try
            {
                using var scope = _scopeFactory.CreateScope();
                scope.ServiceProvider.GetRequiredService<IVisitorSessionService>().UpsertRange(buffer);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to save visitor sessions");
                return false;
            }
        }
    }
}
