using System;
using System.Threading;
using System.Threading.Tasks;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace digioz.Portal.Web.Services
{
    /// <summary>Settings from the "DataRetention" configuration section. A value of 0 keeps a table forever.</summary>
    public sealed class DataRetentionOptions
    {
        // Off unless configured, so data is never deleted by surprise
        public bool Enabled { get; set; }
        public int VisitorSessionDays { get; set; } = 7;
        public int VisitorInfoDays { get; set; } = 90;
        public int LogDays { get; set; } = 30;
        public int IntervalHours { get; set; } = 6;
    }

    /// <summary>Periodically deletes visitor and log rows that are older than the configured retention.</summary>
    public sealed class DataRetentionService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly DataRetentionOptions _options;
        private readonly ILogger<DataRetentionService> _logger;

        public DataRetentionService(IServiceScopeFactory scopeFactory, IOptions<DataRetentionOptions> options,
            ILogger<DataRetentionService> logger)
        {
            _scopeFactory = scopeFactory;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.Enabled) return;

            try
            {
                // Let the application finish warming up first
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    await CleanupAsync(stoppingToken);
                    await Task.Delay(TimeSpan.FromHours(Math.Clamp(_options.IntervalHours, 1, 24 * 7)), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // shutdown
            }
        }

        public async Task CleanupAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var services = scope.ServiceProvider;

            // VisitorSession stores local time; VisitorInfo and Log store UTC
            await PurgeAsync("VisitorSession", _options.VisitorSessionDays, DateTime.Now,
                end => services.GetRequiredService<IVisitorSessionService>()
                    .DeleteByDateRangeAsync(null, end, cancellationToken: cancellationToken), cancellationToken);

            await PurgeAsync("VisitorInfo", _options.VisitorInfoDays, DateTime.UtcNow,
                end => services.GetRequiredService<IVisitorInfoService>()
                    .DeleteByDateRangeAsync(null, end, cancellationToken: cancellationToken), cancellationToken);

            await PurgeAsync("Log", _options.LogDays, DateTime.UtcNow,
                end => services.GetRequiredService<ILogService>()
                    .DeleteByDateRangeAsync(null, end, cancellationToken: cancellationToken), cancellationToken);
        }

        private async Task PurgeAsync(string table, int retentionDays, DateTime now, Func<DateTime, Task<int>> delete,
            CancellationToken cancellationToken)
        {
            if (retentionDays <= 0) return;

            try
            {
                // The end date is inclusive, so today plus the previous 'retentionDays' days are kept
                var removed = await delete(now.Date.AddDays(-retentionDays - 1));
                if (removed > 0)
                    _logger.LogInformation("Data retention removed {Count} {Table} rows", removed, table);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Data retention failed for the {Table} table", table);
            }
        }
    }
}
