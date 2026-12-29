using System.Threading;
using System.Threading.Channels;
using digioz.Portal.Bo;

namespace digioz.Portal.Web.Logging
{
    public sealed class DbLogQueue
    {
        private readonly Channel<Log> _channel = Channel.CreateBounded<Log>(
            new BoundedChannelOptions(10_000) { FullMode = BoundedChannelFullMode.DropOldest });

        // Set while log rows are being saved, so that the save cannot generate more rows to save
        internal static readonly AsyncLocal<bool> IsWriting = new();

        public ChannelReader<Log> Reader => _channel.Reader;
        public bool TryEnqueue(Log item) => _channel.Writer.TryWrite(item);
    }
}
