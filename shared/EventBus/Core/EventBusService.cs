namespace EventBus.Core;

using System.Text.Json;
using EventBus.Abstractions;
using EventBus.Core.Options;
using MessagingExtension.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// Default implementation of IEventBus using MessagingProvider.
/// </summary>
public sealed class EventBusService : IEventBus
{
	private readonly IOptionsMonitor<EventBusOptions> _optionsMonitor;
	private readonly ILogger<EventBusService> _logger;
	private readonly IEventReliabilityStore? _reliabilityStore;
	private readonly EventMessagePublisher _publisher;
	private readonly JsonSerializerOptions _jsonOptions;

	public EventBusService(
	    IOptionsMonitor<EventBusOptions> optionsMonitor,
	    EventMessagePublisher publisher,
	    IServiceProvider serviceProvider,
	    ILogger<EventBusService> logger)
	{
		_optionsMonitor = optionsMonitor;
		_publisher = publisher;
		_reliabilityStore = serviceProvider.GetService<IEventReliabilityStore>();
		_logger = logger;
		_jsonOptions = new JsonSerializerOptions
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
			WriteIndented = false
		};
	}

	/// <inheritdoc />
	public async Task<bool> PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
	    where TEvent : IIntegrationEvent
	{
		var options = _optionsMonitor.CurrentValue;
		if (!options.Enabled)
		{
			_logger.LogDebug("EventBus is disabled, skipping publish for {EventType}", typeof(TEvent).Name);
			return true;
		}

		var eventTypeName = typeof(TEvent).Name;
		var routingKey = BuildRoutingKey(@event);

		var headers = new Dictionary<string, string>
			{
				["event-id"] = @event.EventId.ToString(),
				["event-type"] = eventTypeName,
				["source-service"] = @event.SourceService,
				["occurred-on"] = @event.OccurredOn.ToString("O"),
				["correlation-id"] = @event.CorrelationId ?? string.Empty
			};
		var message = new EventOutboxMessage(@event.EventId.ToString(), @event.EventId.ToString(), eventTypeName,
			@event.SourceService, options.DefaultExchange, routingKey,
			JsonSerializer.Serialize(@event, _jsonOptions), options.PersistentMessages, headers,
			DateTimeOffset.UtcNow.AddMinutes(Math.Max(1, options.OutboxTtlMinutes)));

		if (options.OutboxEnabled && _reliabilityStore is not null)
		{
			await _reliabilityStore.EnqueueOutboxAsync(message, TimeSpan.FromMinutes(Math.Max(1, options.OutboxTtlMinutes)), cancellationToken).ConfigureAwait(false);
			if (await _publisher.PublishAsync(message, cancellationToken).ConfigureAwait(false))
				await _reliabilityStore.RemoveOutboxAsync(message, cancellationToken).ConfigureAwait(false);
			return true;
		}
		if (options.OutboxEnabled)
		{
			_logger.LogError("EventBus Outbox is enabled but no reliability store is configured; event {EventId} was not published.", @event.EventId);
			return false;
		}

		return await _publisher.PublishAsync(message, cancellationToken).ConfigureAwait(false);
	}

	/// <inheritdoc />
	public async Task<int> PublishManyAsync<TEvent>(IEnumerable<TEvent> events, CancellationToken cancellationToken = default)
	    where TEvent : IIntegrationEvent
	{
		var successCount = 0;
		foreach (var @event in events)
		{
			if (await PublishAsync(@event, cancellationToken).ConfigureAwait(false))
			{
				successCount++;
			}
		}
		return successCount;
	}

	private string BuildRoutingKey(IIntegrationEvent @event)
	{
		// Format: event.{service}.{eventType}
		// Example: event.identity.usercreated
		var eventTypeName = @event.GetType().Name.ToLowerInvariant();
		var serviceName = @event.SourceService.ToLowerInvariant();
		return $"{_optionsMonitor.CurrentValue.RoutingKeyPrefix}.{serviceName}.{eventTypeName}";
	}
}
