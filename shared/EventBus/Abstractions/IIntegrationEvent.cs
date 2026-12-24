namespace EventBus.Abstractions;

/// <summary>
/// Base interface for all integration events that are published across service boundaries.
/// Integration events enable loose coupling between microservices.
/// </summary>
public interface IIntegrationEvent
{
	/// <summary>
	/// Unique identifier for this specific event instance.
	/// </summary>
	Guid EventId { get; }

	/// <summary>
	/// UTC timestamp when the event was created.
	/// </summary>
	DateTimeOffset OccurredOn { get; }

	/// <summary>
	/// Name of the service that published this event.
	/// </summary>
	string SourceService { get; }

	/// <summary>
	/// Correlation ID for distributed tracing.
	/// </summary>
	string? CorrelationId { get; }

	/// <summary>
	/// User ID who triggered the action (if applicable).
	/// </summary>
	Guid? TriggeredBy { get; }
}
