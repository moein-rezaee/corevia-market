namespace EventBus.Core;

using EventBus.Abstractions;

/// <summary>
/// Base class for all integration events.
/// Provides common properties and functionality for event tracking.
/// </summary>
public abstract record IntegrationEvent : IIntegrationEvent
{
	/// <inheritdoc />
	public Guid EventId { get; init; } = Guid.NewGuid();

	/// <inheritdoc />
	public DateTimeOffset OccurredOn { get; init; } = DateTimeOffset.UtcNow;

	/// <inheritdoc />
	public abstract string SourceService { get; }

	/// <inheritdoc />
	public string? CorrelationId { get; init; }

	/// <inheritdoc />
	public Guid? TriggeredBy { get; init; }

	/// <summary>
	/// Gets the event type name for routing purposes.
	/// </summary>
	public string EventType => GetType().Name;
}
