namespace DidarSyncService.Domain.Entities;

public sealed record SyncCursor
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; init; }
    public string? StringValue { get; init; }
    public DateTimeOffset? DateTimeValue { get; init; }
    public long? LongValue { get; init; }
    public DateTimeOffset UpdatedAt { get; init; } = DateTimeOffset.UtcNow;
}
