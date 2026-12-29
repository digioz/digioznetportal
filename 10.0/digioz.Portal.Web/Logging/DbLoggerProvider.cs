using System;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace digioz.Portal.Web.Logging
{
    public sealed class DbLoggerProvider : ILoggerProvider
    {
        private readonly DbLogQueue _queue;
        private readonly DbLoggerOptions _options;

        public DbLoggerProvider(DbLogQueue queue, IOptions<DbLoggerOptions> options)
        {
            _queue = queue ?? throw new ArgumentNullException(nameof(queue));
            _options = options?.Value ?? new DbLoggerOptions();
        }

        public ILogger CreateLogger(string categoryName) => new DbLogger(categoryName, _queue, _options);

        public void Dispose() { }
    }
}
