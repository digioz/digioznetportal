using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using digioz.Portal.Bo;
using digioz.Portal.Dal.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace digioz.Portal.Web.Logging
{
    /// <summary>Saves queued log entries in batches, off the threads that produce them.</summary>
    public sealed class DbLogWriterService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly DbLogQueue _queue;

        public DbLogWriterService(IServiceScopeFactory scopeFactory, DbLogQueue queue)
        {
            _scopeFactory = scopeFactory;
            _queue = queue;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (await _queue.Reader.WaitToReadAsync(stoppingToken).ConfigureAwait(false))
                {
                    if (!WriteBatch())
                        await Task.Delay(500, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // shutdown
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            await base.StopAsync(cancellationToken);

            // Flush whatever is still queued
            while (!cancellationToken.IsCancellationRequested && _queue.Reader.Count > 0 && WriteBatch())
            {
            }
        }

        private bool WriteBatch()
        {
            var buffer = new List<Log>(256);
            while (buffer.Count < 256 && _queue.Reader.TryRead(out var item))
                buffer.Add(item);

            if (buffer.Count == 0) return true;

            DbLogQueue.IsWriting.Value = true;
            try
            {
                using var scope = _scopeFactory.CreateScope();
                scope.ServiceProvider.GetRequiredService<ILogService>().AddRange(buffer);
                return true;
            }
            catch
            {
                // Logging must never break the application; other providers still receive these messages
                return false;
            }
            finally
            {
                DbLogQueue.IsWriting.Value = false;
            }
        }
    }
}
