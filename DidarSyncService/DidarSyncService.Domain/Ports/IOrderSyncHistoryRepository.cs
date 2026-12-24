using DidarSyncService.Domain.Entities;

namespace DidarSyncService.Domain.Ports;

public interface IOrderSyncHistoryRepository
{
    Task<OrderSyncHistory> AddAsync(OrderSyncHistory entry, CancellationToken cancellationToken = default);
    Task<OrderSyncHistory> UpdateAsync(OrderSyncHistory entry, CancellationToken cancellationToken = default);
    Task<bool> HasBeenSyncedAsync(string didarOrderId, CancellationToken cancellationToken = default);
    Task<OrderSyncHistory?> GetLatestByDidarOrderIdAsync(string didarOrderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<OrderSyncHistory>> GetRetryableAsync(int limit = 100, CancellationToken cancellationToken = default);
    Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default);
}
