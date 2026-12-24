namespace EventBus.Abstractions;

/// <summary>
/// Event bus interface for publishing integration events across microservices.
/// </summary>
public interface IEventBus
{
	/// <summary>
	/// Publishes an integration event to the message broker.
	/// </summary>
	/// <typeparam name="TEvent">Type of the event.</typeparam>
	/// <param name="event">The event to publish.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>True if published successfully, false otherwise.</returns>
	Task<bool> PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
	    where TEvent : IIntegrationEvent;

	/// <summary>
	/// Publishes multiple integration events to the message broker.
	/// </summary>
	/// <typeparam name="TEvent">Type of the events.</typeparam>
	/// <param name="events">The events to publish.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>Number of successfully published events.</returns>
	Task<int> PublishManyAsync<TEvent>(IEnumerable<TEvent> events, CancellationToken cancellationToken = default)
	    where TEvent : IIntegrationEvent;
}
