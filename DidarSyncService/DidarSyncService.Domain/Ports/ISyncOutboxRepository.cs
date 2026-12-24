using DidarSyncService.Domain.Entities;

namespace DidarSyncService.Domain.Ports;

public interface ISyncOutboxRepository
{
    Task EnqueueAsync(SyncOutboxType type, string key, string source, DateTimeOffset nextAttemptAt, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SyncOutbox>> GetPageAsync(int maxItems, SyncOutboxStatus? status = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SyncOutbox>> GetDueAsync(int maxItems, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<bool> TryAcquireAsync(Guid id, string lockOwner, DateTimeOffset now, DateTimeOffset lockedUntil, CancellationToken cancellationToken = default);
    Task MarkSucceededAsync(Guid id, DateTimeOffset completedAt, CancellationToken cancellationToken = default);
    Task MarkFailedAsync(Guid id, DateTimeOffset now, DateTimeOffset nextAttemptAt, string errorMessage, string? stackTrace, CancellationToken cancellationToken = default);
    Task<bool> RetryAsync(Guid id, DateTimeOffset nextAttemptAt, string source, CancellationToken cancellationToken = default);
}
