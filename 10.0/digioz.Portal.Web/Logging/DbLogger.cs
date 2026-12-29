using System;
using System.Text;
using digioz.Portal.Bo;
using Microsoft.Extensions.Logging;

namespace digioz.Portal.Web.Logging
{
    internal sealed class DbLogger : ILogger
    {
        private readonly string _category;
        private readonly DbLogQueue _queue;
        private readonly DbLoggerOptions _options;

        public DbLogger(string category, DbLogQueue queue, DbLoggerOptions options)
        {
            _category = category;
            _queue = queue;
            _options = options;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => _options.IncludeScopes ? new NoopScope() : NoopScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= _options.MinLevel && logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel) || formatter is null || DbLogQueue.IsWriting.Value) return;

            try
            {
                var message = formatter(state, exception);
                if (string.IsNullOrWhiteSpace(message) && exception is null) return;

                var logEvent = $"{logLevel}|{_category}|{eventId.Id}";
                var exceptionText = exception?.ToString();

                var entity = new Log
                {
                    Message = BuildMessage(message, eventId, logLevel),
                    Exception = exceptionText,
                    LogEvent = logEvent,
                    Timestamp = DateTime.UtcNow
                };

                _queue.TryEnqueue(entity);
            }
            catch
            {
                // Avoid recursive logging if something goes wrong
            }
        }

        private static string BuildMessage(string message, EventId eventId, LogLevel level)
        {
            var sb = new StringBuilder();
            sb.Append('[').Append(level).Append(']');
            if (eventId.Id != 0) sb.Append(" (EventId: ").Append(eventId.Id).Append(')');
            sb.Append(' ').Append(message);
            return sb.ToString();
        }

        private sealed class NoopScope : IDisposable
        {
            public static readonly NoopScope Instance = new NoopScope();
            public void Dispose() { }
        }
    }
}
