using DidarSyncService.Domain.Ports;

namespace DidarSyncService.Application.Contracts;

public interface IDidarOrderSource
{
    Task<IReadOnlyList<DidarOrderSyncInput>> FetchOrdersAsync(
        DateTimeOffset? changedAfter,
        IReadOnlyCollection<string>? statuses,
        int? maxItems = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DidarOrderSyncInput>> FetchOrdersByIdsAsync(
        IReadOnlyCollection<string> ids,
        CancellationToken cancellationToken = default);

    Task AdvanceProcessedCursorAsync(
        IReadOnlyCollection<DidarOrderSyncInput> processedOrders,
        CancellationToken cancellationToken = default);
}
