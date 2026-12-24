namespace DidarSyncService.Domain.Entities;

public sealed record ProductSnapshot
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Provider { get; init; }
    public int Version { get; init; }
    public ProductSnapshotStatus Status { get; init; } = ProductSnapshotStatus.Building;
    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; init; }
    public bool IsActive { get; init; }
    public int TotalProducts { get; init; }
    public int FailedProducts { get; init; }
    public string? ErrorMessage { get; init; }
}

public enum ProductSnapshotStatus
{
    Building = 0,
    Completed = 1,
    Failed = 2,
    Archived = 3
}
