using EventBus.Core;

namespace CDCExtension.Events;

/// <summary>
/// Base class for CDC-triggered integration events.
/// </summary>
public abstract record CDCIntegrationEvent : IntegrationEvent
{
	/// <summary>
	/// The entity ID that changed.
	/// </summary>
	public required long EntityId { get; init; }

	/// <summary>
	/// The type of change operation.
	/// </summary>
	public required ChangeOperation Operation { get; init; }
}

/// <summary>
/// Type of change operation.
/// </summary>
public enum ChangeOperation
{
	Created = 1,
	Updated = 2,
	Deleted = 3
}
