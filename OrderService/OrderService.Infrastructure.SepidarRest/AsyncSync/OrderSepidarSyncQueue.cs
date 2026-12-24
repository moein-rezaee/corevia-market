using System.Threading.Channels;

namespace OrderService.Infrastructure.SepidarRest.AsyncSync;

internal sealed class OrderSepidarSyncQueue : IOrderSepidarSyncQueue
{
    private readonly Channel<OrderSepidarSyncRequest> _channel = Channel.CreateUnbounded<OrderSepidarSyncRequest>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask EnqueueAsync(OrderSepidarSyncRequest request, CancellationToken cancellationToken)
        => _channel.Writer.WriteAsync(request, cancellationToken);

    public ValueTask<OrderSepidarSyncRequest> DequeueAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAsync(cancellationToken);
}

