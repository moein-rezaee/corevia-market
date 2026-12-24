namespace DidarSyncService.Domain.Entities;

public sealed record OrderSyncHistory
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string DidarOrderId { get; init; }
    public string? OrderNumber { get; init; }
    public string DidarStatus { get; init; } = string.Empty;
    public OrderSyncStatus Status { get; init; } = OrderSyncStatus.Pending;
    public string? SepidarOrderId { get; init; }
    public string? SepidarInvoiceId { get; init; }
    public string? SepidarCustomerId { get; init; }
    public bool CustomerCreated { get; init; }
    public int ItemCount { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = "IRR";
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
    public string Source { get; init; } = "BackgroundJob";
}

public enum OrderSyncStatus
{
    Pending = 0,
    Processing = 1,
    Success = 2,
    Failed = 3,
    Skipped = 4,
    NotMapped = 5
}
