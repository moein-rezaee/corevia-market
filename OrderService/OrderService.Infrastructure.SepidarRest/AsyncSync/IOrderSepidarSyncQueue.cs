namespace OrderService.Infrastructure.SepidarRest.AsyncSync;

internal interface IOrderSepidarSyncQueue
{
    ValueTask EnqueueAsync(OrderSepidarSyncRequest request, CancellationToken cancellationToken);
    ValueTask<OrderSepidarSyncRequest> DequeueAsync(CancellationToken cancellationToken);
}

