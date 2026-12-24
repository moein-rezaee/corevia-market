namespace EventBus.Abstractions;

/// <summary>
/// Interface for handling integration events.
/// Implement this interface to subscribe to events from other services.
/// </summary>
/// <typeparam name="TEvent">Type of the event to handle.</typeparam>
public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
	/// <summary>
	/// Handles the received event.
	/// </summary>
	/// <param name="event">The event to handle.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
}
