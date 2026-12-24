namespace DidarSyncService.Domain.Entities;

public sealed record SyncOutbox
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public SyncOutboxType Type { get; init; }
    public string Key { get; init; } = string.Empty;
    public SyncOutboxStatus Status { get; init; } = SyncOutboxStatus.Pending;
    public int Attempt { get; init; }
    public DateTimeOffset NextAttemptAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastAttemptAt { get; init; }
    public string Source { get; init; } = string.Empty;
    public string? LastErrorMessage { get; init; }
    public string? LastErrorStackTrace { get; init; }
    public DateTimeOffset? LockedUntil { get; init; }
    public string? LockOwner { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
}

public enum SyncOutboxType
{
    ProductSyncByCode = 0,
    OrderSyncByDidarOrderId = 1
}

public enum SyncOutboxStatus
{
    Pending = 0,
    Processing = 1,
    Failed = 2,
    Succeeded = 3
}
