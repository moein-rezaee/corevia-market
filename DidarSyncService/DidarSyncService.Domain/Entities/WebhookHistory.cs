namespace DidarSyncService.Domain.Entities;

public sealed record WebhookHistory
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Topic { get; init; } = string.Empty;
    public string Source { get; init; } = "Didar";
    public string HttpMethod { get; init; } = "POST";
    public string Endpoint { get; init; } = string.Empty;
    public string? RequestHeaders { get; init; }
    public string? RequestBody { get; init; }
    public string? EntityType { get; init; }
    public string? EntityId { get; init; }
    public WebhookProcessingStatus Status { get; init; } = WebhookProcessingStatus.Received;
    public string? ResponseBody { get; init; }
    public int? ResponseStatusCode { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorStackTrace { get; init; }
    public string? ProviderAction { get; init; }
    public string? ProviderEntityId { get; init; }
    public long? ProcessingDurationMs { get; init; }
    public DateTimeOffset ReceivedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAt { get; init; }
    public string? CallerIpAddress { get; init; }
    public string? CallerUserAgent { get; init; }
    public string? WebhookSignature { get; init; }
    public bool? SignatureValid { get; init; }
}

public enum WebhookProcessingStatus
{
    Received = 0,
    Processing = 1,
    Success = 2,
    Failed = 3,
    Ignored = 4,
    Rejected = 5
}
