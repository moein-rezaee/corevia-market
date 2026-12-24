namespace DidarSyncService.Domain.Entities;

public sealed record ProductSyncHistory
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid? SnapshotId { get; init; }
    public required string ProviderProductId { get; init; }
    public required string ProviderProductCode { get; init; }
    public string? DidarProductId { get; init; }
    public string? ProductTitle { get; init; }
    public ProductSyncStatus Status { get; init; } = ProductSyncStatus.Pending;
    public decimal? StockQuantity { get; init; }
    public decimal? RegularPrice { get; init; }
    public int Attempt { get; init; } = 1;
    public int MaxAttempts { get; init; } = 3;
    public string? ErrorMessage { get; init; }
    public string? ErrorStackTrace { get; init; }
    public string? RequestPayload { get; init; }
    public string? ResponsePayload { get; init; }
    public long? ProcessingDurationMs { get; init; }
    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; init; }
    public Guid? BatchId { get; init; }
    public bool IsInitialSync { get; init; }
    public string Source { get; init; } = "BackgroundJob";
}

public enum ProductSyncStatus
{
    Pending = 0,
    Processing = 1,
    Created = 2,
    Updated = 3,
    Failed = 4,
    Skipped = 5
}
