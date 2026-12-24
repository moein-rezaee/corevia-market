namespace EventBus.Abstractions;

public sealed record EventAuthContext(
    string EventType,
    string SourceService,
    string? EventId,
    string? RoutingKey);
