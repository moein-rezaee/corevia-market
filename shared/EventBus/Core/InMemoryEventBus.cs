namespace EventBus.Core;

using EventBus.Abstractions;
using EventBus.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// In-memory implementation of IEventBus for development and testing.
/// Events are logged but not persisted or sent to any message broker.
/// </summary>
public sealed class InMemoryEventBus : IEventBus
{
	private readonly EventBusOptions _options;
	private readonly ILogger<InMemoryEventBus> _logger;
	private readonly List<IIntegrationEvent> _publishedEvents = new();
	private readonly object _lock = new();

	public InMemoryEventBus(
	    IOptions<EventBusOptions> options,
	    ILogger<InMemoryEventBus> logger)
	{
		_options = options.Value;
		_logger = logger;
	}

	/// <summary>
	/// Gets all events that have been published (for testing purposes).
	/// </summary>
	public IReadOnlyList<IIntegrationEvent> PublishedEvents
	{
		get
		{
			lock (_lock)
			{
				return _publishedEvents.ToList().AsReadOnly();
			}
		}
	}

	/// <inheritdoc />
	public Task<bool> PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
	    where TEvent : IIntegrationEvent
	{
		if (!_options.Enabled)
		{
			_logger.LogDebug("EventBus is disabled, skipping publish for {EventType}", typeof(TEvent).Name);
			return Task.FromResult(true);
		}

		lock (_lock)
		{
			_publishedEvents.Add(@event);
		}

		_logger.LogInformation(
		    "[InMemory] Published event {EventType} with ID {EventId} from {Service}",
		    typeof(TEvent).Name, @event.EventId, @event.SourceService);

		return Task.FromResult(true);
	}

	/// <inheritdoc />
	public Task<int> PublishManyAsync<TEvent>(IEnumerable<TEvent> events, CancellationToken cancellationToken = default)
	    where TEvent : IIntegrationEvent
	{
		var count = 0;
		foreach (var @event in events)
		{
			lock (_lock)
			{
				_publishedEvents.Add(@event);
			}

			_logger.LogInformation(
			    "[InMemory] Published event {EventType} with ID {EventId} from {Service}",
			    typeof(TEvent).Name, @event.EventId, @event.SourceService);

			count++;
		}

		return Task.FromResult(count);
	}

	/// <summary>
	/// Clears all published events (for testing purposes).
	/// </summary>
	public void ClearEvents()
	{
		lock (_lock)
		{
			_publishedEvents.Clear();
		}
	}
}
