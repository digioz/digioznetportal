using System.Threading.Channels;
using digioz.Portal.Bo;

namespace digioz.Portal.Web.Logging
{
    public sealed class VisitorSessionQueue
    {
        private readonly Channel<VisitorSession> _channel = Channel.CreateBounded<VisitorSession>(
            new BoundedChannelOptions(10_000)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });

        public ChannelReader<VisitorSession> Reader => _channel.Reader;
        public bool TryEnqueue(VisitorSession item) => _channel.Writer.TryWrite(item);
    }
}
