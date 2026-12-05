namespace InverterAccessService.Utilities
{
    using System.Threading.Channels;

    public class AsyncRequestQueue<T>
    {
        // A bounded channel enforces a capacity limit, preventing memory issues (backpressure)
        private readonly Channel<T> _requestChannel = Channel.CreateBounded<T>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.Wait // Wait until space becomes available
        });

        public Channel<T> RequestChannel { get { return _requestChannel; } }

        // 1. Producer: Adds an incoming request to the queue asynchronously
        public async ValueTask EnqueueRequestAsync(T requestData, ILogger logger)
        {
            if (logger.IsEnabled(LogLevel.Trace))
            {
                int i = _requestChannel.Reader.Count;
                logger.LogTrace("AsyncRequestQueue.EnqueueRequestAsync - Count: {i}", i);
            }
            await _requestChannel.Writer.WriteAsync(requestData);
        }

        // 2. Consumer: Processes requests one by one from the queue
        public async Task StartProcessingAsync(CancellationToken cancellationToken)
        {
            // ReadAllAsync yields items as they become available in the queue
            await foreach (var request in _requestChannel.Reader.ReadAllAsync(cancellationToken))
            {
                await ProcessRequestAsync(request);
            }
        }

        private async Task ProcessRequestAsync(T request)
        {
            await Task.Delay(500); // Simulate asynchronous work
        }
    }

}
