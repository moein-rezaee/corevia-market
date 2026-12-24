namespace EventBus.Core;

using System.Reflection;
using System.Text;
using System.Text.Json;
using EventBus.Abstractions;
using EventBus.Core.Options;
using MessagingExtension.Provider.RabbitMQ;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public sealed class EventBusConsumerHostedService : BackgroundService
{
	private static readonly TimeSpan StartupRetryDelay = TimeSpan.FromSeconds(10);

	private readonly IServiceProvider _serviceProvider;
	private readonly IOptionsMonitor<EventBusOptions> _optionsMonitor;
	private readonly IOptionsMonitor<RabbitMqOptions> _rabbitOptionsMonitor;
	private readonly ILogger<EventBusConsumerHostedService> _logger;
	private readonly IEventAuthTokenValidator _tokenValidator;
	private readonly IEventReliabilityStore? _reliabilityStore;
	private readonly EventMessagePublisher _publisher;
	private readonly JsonSerializerOptions _jsonOptions;
	private readonly Dictionary<string, Type> _eventTypeMap;
	private IConnection? _connection;
	private IModel? _channel;
	private AsyncEventingBasicConsumer? _consumer;

	public EventBusConsumerHostedService(
	    IServiceProvider serviceProvider,
	    IOptionsMonitor<EventBusOptions> optionsMonitor,
	    IOptionsMonitor<RabbitMqOptions> rabbitOptionsMonitor,
	    IEventAuthTokenValidator tokenValidator,
	    EventMessagePublisher publisher,
	    ILogger<EventBusConsumerHostedService> logger)
	{
		_serviceProvider = serviceProvider;
		_optionsMonitor = optionsMonitor;
		_rabbitOptionsMonitor = rabbitOptionsMonitor;
		_tokenValidator = tokenValidator;
		_publisher = publisher;
		_reliabilityStore = serviceProvider.GetService<IEventReliabilityStore>();
		_logger = logger;
		_jsonOptions = new JsonSerializerOptions
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
			WriteIndented = false
		};
		_eventTypeMap = BuildEventTypeMap();
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			var options = _optionsMonitor.CurrentValue;
			if (!options.Enabled || !options.ConsumerEnabled)
			{
				_logger.LogDebug("EventBus consumer is disabled.");
				await Task.Delay(StartupRetryDelay, stoppingToken);
				continue;
			}

			var rabbitOptions = _rabbitOptionsMonitor.CurrentValue;
			if (!rabbitOptions.IsConfigured)
			{
				_logger.LogDebug("RabbitMQ is not configured for this deployment (RABBITMQ_HOST is unset); EventBus consumer stays idle.");
				await Task.Delay(StartupRetryDelay, stoppingToken);
				continue;
			}

			if (rabbitOptions.IsIncomplete)
			{
				_logger.LogError(
					"RabbitMQ is partially configured (RABBITMQ_HOST={Host}) but RABBITMQ_USERNAME/RABBITMQ_PASSWORD are missing. " +
					"EventBus:ConsumerEnabled is on for this deployment, so complete the RabbitMQ secret in Vault/Consul before it can start.",
					rabbitOptions.Host);
				await Task.Delay(StartupRetryDelay, stoppingToken);
				continue;
			}

			try
			{
				EnsureConnection();

				if (_channel == null || !_channel.IsOpen)
				{
					_logger.LogError("EventBus consumer could not open RabbitMQ channel.");
					await Task.Delay(StartupRetryDelay, stoppingToken);
					continue;
				}

				_channel.ExchangeDeclare(
				    exchange: options.DefaultExchange,
				    type: options.ExchangeType,
				    durable: true,
				    autoDelete: false);

				var queueName = GetQueueName(options);
				_channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);
				_channel.BasicQos(0, options.ConsumerPrefetchCount, false);

				foreach (var eventType in _eventTypeMap.Keys)
				{
					var routingKey = $"{options.RoutingKeyPrefix}.*.{eventType}";
					_channel.QueueBind(queue: queueName, exchange: options.DefaultExchange, routingKey: routingKey);
				}

				_consumer = new AsyncEventingBasicConsumer(_channel);
				_consumer.Received += OnMessageReceivedAsync;

				_channel.BasicConsume(queue: queueName, autoAck: false, consumer: _consumer);

				_logger.LogInformation("EventBus consumer started. Queue: {Queue}, Exchange: {Exchange}",
				    queueName, options.DefaultExchange);

				await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception ex)
			{
				ResetConnection();
				_logger.LogError(ex, "Failed to start EventBus consumer. Retrying in {DelaySeconds} seconds.", StartupRetryDelay.TotalSeconds);
				await Task.Delay(StartupRetryDelay, stoppingToken);
			}
		}
	}

	private async Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs args)
	{
		if (_channel == null || !_channel.IsOpen)
		{
			return;
		}

		var messageBody = Encoding.UTF8.GetString(args.Body.ToArray());
		var eventTypeName = ResolveEventTypeName(args);

		if (string.IsNullOrWhiteSpace(eventTypeName) || !_eventTypeMap.TryGetValue(eventTypeName, out var eventType))
		{
			_logger.LogWarning("Unknown event type '{EventType}'. RoutingKey: {RoutingKey}", eventTypeName, args.RoutingKey);
			_channel.BasicAck(args.DeliveryTag, multiple: false);
			return;
		}

		try
		{
			var options = _optionsMonitor.CurrentValue;
			var headerEventId = ReadHeader(args, "event-id");
			if (options.AuthEnabled)
			{
				var sourceService = ReadHeader(args, "source-service");
				var authEventId = headerEventId;
				var token = ReadHeader(args, "event-auth-token");
				if (string.IsNullOrWhiteSpace(token))
				{
					if (options.RequireAuthToken)
					{
						_logger.LogWarning("Refreshing auth and retrying event '{EventType}' due to missing auth token.", eventTypeName);
						var refreshed = await RepublishWithoutStoredTokenAsync(args, messageBody, eventTypeName, sourceService, authEventId, CancellationToken.None).ConfigureAwait(false);
						if (refreshed) _channel.BasicAck(args.DeliveryTag, multiple: false);
						else
						{
							_channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
							_logger.LogError("Event '{EventType}' was rejected without requeue because auth refresh could not be scheduled.", eventTypeName);
						}
						return;
					}
				}
				else
				{
					var authContext = new EventAuthContext(eventTypeName, sourceService ?? string.Empty, authEventId, args.RoutingKey);
					var validation = await _tokenValidator.ValidateAsync(token, authContext, CancellationToken.None).ConfigureAwait(false);
					if (!validation.IsValid)
					{
						// A validation failure is permanent for this message (for example,
						// an invalid subject). Republishing it with a refreshed token creates
						// a hot retry loop and can starve the sync queues.
						_logger.LogWarning("Rejecting event '{EventType}' without retry after auth validation failure: {Error}", eventTypeName, validation.Error);
						_channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
						return;
					}
				}
			}

			var @event = JsonSerializer.Deserialize(messageBody, eventType, _jsonOptions);
			if (@event == null)
			{
				_logger.LogWarning("Failed to deserialize event type '{EventType}'.", eventTypeName);
				_channel.BasicAck(args.DeliveryTag, multiple: false);
				return;
			}

			var eventId = (@event as IIntegrationEvent)?.EventId.ToString() ?? headerEventId;
			var inboxClaimed = true;
			if (options.InboxEnabled && _reliabilityStore is not null && !string.IsNullOrWhiteSpace(eventId))
				inboxClaimed = await _reliabilityStore.TryBeginInboxAsync(GetQueueName(options), eventId!, TimeSpan.FromMinutes(Math.Max(1, options.InboxTtlMinutes))).ConfigureAwait(false);
			if (!inboxClaimed)
			{
				_logger.LogInformation("Ignored duplicate event {EventId} for queue {Queue}.", eventId, GetQueueName(options));
				_channel.BasicAck(args.DeliveryTag, multiple: false);
				return;
			}

			await DispatchToHandlersAsync(@event, eventType, CancellationToken.None).ConfigureAwait(false);
			if (options.InboxEnabled && _reliabilityStore is not null && !string.IsNullOrWhiteSpace(eventId))
				await _reliabilityStore.CompleteInboxAsync(GetQueueName(options), eventId!, TimeSpan.FromMinutes(Math.Max(1, options.InboxTtlMinutes))).ConfigureAwait(false);
			if (options.ReplyEnabled && _reliabilityStore is not null)
			{
				var correlationId = ReadHeader(args, "correlation-id");
				if (!string.IsNullOrWhiteSpace(correlationId))
					await _reliabilityStore.StoreReplyAsync(correlationId!, messageBody, TimeSpan.FromMinutes(Math.Max(1, options.InboxTtlMinutes))).ConfigureAwait(false);
			}
			_channel.BasicAck(args.DeliveryTag, multiple: false);
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Error handling event '{EventType}'.", eventTypeName);
			var failedEventId = ReadHeader(args, "event-id");
			var settings = _optionsMonitor.CurrentValue;
			var scheduled = false;
			try
			{
				if (_reliabilityStore is not null && !string.IsNullOrWhiteSpace(failedEventId))
				{
					await _reliabilityStore.AbandonInboxAsync(GetQueueName(settings), failedEventId!).ConfigureAwait(false);
				}

				scheduled = settings.OutboxEnabled && _reliabilityStore is not null
					? await ScheduleRetryAsync(args, messageBody, eventTypeName, failedEventId).ConfigureAwait(false)
					: false;
			}
			catch (Exception retryEx)
			{
				_logger.LogError(retryEx, "Could not persist failed event '{EventType}' to Redis Outbox.", eventTypeName);
			}
			if (scheduled)
			{
				_channel.BasicAck(args.DeliveryTag, multiple: false);
				_logger.LogWarning("Event '{EventType}' was acknowledged and deferred to Redis Outbox; immediate requeue is disabled to prevent a retry storm.", eventTypeName);
			}
			else
			{
				_channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
				_logger.LogError("Event '{EventType}' was rejected without requeue because Redis Outbox retry is unavailable.", eventTypeName);
			}
		}
	}

	private async Task<bool> RepublishWithoutStoredTokenAsync(BasicDeliverEventArgs args, string body, string eventType, string? sourceService, string? eventId, CancellationToken cancellationToken)
	{
		var message = BuildRetryMessage(args, body, eventType, sourceService, eventId);
		var settings = _optionsMonitor.CurrentValue;
		if (settings.OutboxEnabled && _reliabilityStore is not null)
		{
			await _reliabilityStore.EnqueueOutboxAsync(message,
				TimeSpan.FromMinutes(Math.Max(1, settings.OutboxTtlMinutes)), cancellationToken,
				EventBusRetryDelay.Calculate(settings, message.Attempts)).ConfigureAwait(false);
			return true;
		}

		return await _publisher.PublishAsync(message, cancellationToken).ConfigureAwait(false);
	}

	private async Task<bool> ScheduleRetryAsync(BasicDeliverEventArgs args, string body, string eventType, string? eventId)
	{
		if (_reliabilityStore is null) return false;
		var settings = _optionsMonitor.CurrentValue;
		var message = BuildRetryMessage(args, body, eventType, ReadHeader(args, "source-service"), eventId);
		await _reliabilityStore.EnqueueOutboxAsync(message,
			TimeSpan.FromMinutes(Math.Max(1, settings.OutboxTtlMinutes)),
			default,
			EventBusRetryDelay.Calculate(settings, message.Attempts)).ConfigureAwait(false);
		return true;
	}

	private EventOutboxMessage BuildRetryMessage(BasicDeliverEventArgs args, string body, string eventType, string? sourceService, string? eventId)
	{
		var headers = new Dictionary<string, string>();
		foreach (var name in new[] { "event-id", "event-type", "source-service", "occurred-on", "correlation-id" })
		{
			var value = ReadHeader(args, name);
			if (value is not null) headers[name] = value;
		}

		var retryCount = int.TryParse(ReadHeader(args, "eventbus-retry-count"), out var parsed) ? parsed + 1 : 1;
		headers["eventbus-retry-count"] = retryCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
		var stableEventId = eventId ?? Guid.NewGuid().ToString();
		var ttlMinutes = Math.Max(1, _optionsMonitor.CurrentValue.OutboxTtlMinutes);
		return new EventOutboxMessage(stableEventId, stableEventId, eventType, sourceService ?? string.Empty,
			args.Exchange, args.RoutingKey, body, args.BasicProperties?.Persistent ?? true, headers,
			DateTimeOffset.UtcNow.AddMinutes(ttlMinutes), retryCount);
	}

	private static string? ReadHeader(BasicDeliverEventArgs args, string name)
	{
		if (args.BasicProperties?.Headers is null || !args.BasicProperties.Headers.TryGetValue(name, out var value))
		{
			return null;
		}

		return value switch
		{
			byte[] bytes => Encoding.UTF8.GetString(bytes),
			string str => str,
			_ => value?.ToString()
		};
	}

	private async Task DispatchToHandlersAsync(object @event, Type eventType, CancellationToken cancellationToken)
	{
		using var scope = _serviceProvider.CreateScope();
		var handlerType = typeof(IEventHandler<>).MakeGenericType(eventType);
		var handlers = scope.ServiceProvider.GetServices(handlerType).ToArray();

		if (handlers.Length == 0)
		{
			_logger.LogWarning("No handlers registered for event type '{EventType}'.", eventType.Name);
			return;
		}

		var handleMethod = handlerType.GetMethod("HandleAsync");
		if (handleMethod == null)
		{
			_logger.LogWarning("HandleAsync not found for event type '{EventType}'.", eventType.Name);
			return;
		}

		var tasks = new List<Task>(handlers.Length);
		foreach (var handler in handlers)
		{
			tasks.Add((Task)handleMethod.Invoke(handler, new[] { @event, cancellationToken })!);
		}

		await Task.WhenAll(tasks).ConfigureAwait(false);
	}

	private string ResolveEventTypeName(BasicDeliverEventArgs args)
	{
		if (args.BasicProperties?.Headers != null &&
		    args.BasicProperties.Headers.TryGetValue("event-type", out var headerValue) &&
		    headerValue is byte[] bytes)
		{
			return Encoding.UTF8.GetString(bytes).ToLowerInvariant();
		}

		var routingKeyParts = args.RoutingKey?.Split('.');
		return routingKeyParts != null && routingKeyParts.Length > 0
		    ? routingKeyParts[^1].ToLowerInvariant()
		    : string.Empty;
	}

	private string GetQueueName(EventBusOptions options)
	{
		if (!string.IsNullOrWhiteSpace(options.ConsumerQueue))
		{
			return options.ConsumerQueue;
		}

		var entry = Assembly.GetEntryAssembly()?.GetName().Name?.ToLowerInvariant();
		return string.IsNullOrWhiteSpace(entry) ? "eventbus.consumer" : $"{entry}.eventbus";
	}

	private Dictionary<string, Type> BuildEventTypeMap()
	{
		var map = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
		var assemblies = AppDomain.CurrentDomain.GetAssemblies();

		foreach (var assembly in assemblies)
		{
			Type[] types;
			try
			{
				types = assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException ex)
			{
				types = ex.Types.Where(t => t != null).Cast<Type>().ToArray();
			}

			foreach (var type in types)
			{
				if (type.IsAbstract || type.IsInterface)
				{
					continue;
				}

				if (typeof(IIntegrationEvent).IsAssignableFrom(type))
				{
					map[type.Name.ToLowerInvariant()] = type;
				}
			}
		}

		return map;
	}

	private void EnsureConnection()
	{
		if (_connection != null && _connection.IsOpen && _channel != null && _channel.IsOpen)
		{
			return;
		}

		var rabbitOptions = _rabbitOptionsMonitor.CurrentValue;
		var factory = new ConnectionFactory
		{
			HostName = rabbitOptions.Host,
			Port = rabbitOptions.Port,
			VirtualHost = rabbitOptions.VirtualHost ?? "/",
			RequestedConnectionTimeout = TimeSpan.FromSeconds(rabbitOptions.ConnectionTimeoutSeconds),
			AutomaticRecoveryEnabled = true,
			DispatchConsumersAsync = true,
			NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
		};

		if (!string.IsNullOrWhiteSpace(rabbitOptions.Username))
		{
			factory.UserName = rabbitOptions.Username;
		}

		if (!string.IsNullOrWhiteSpace(rabbitOptions.Password))
		{
			factory.Password = rabbitOptions.Password;
		}

		_connection = factory.CreateConnection();
		_channel = _connection.CreateModel();
	}

	private void ResetConnection()
	{
		try
		{
			if (_consumer != null)
			{
				_consumer.Received -= OnMessageReceivedAsync;
				_consumer = null;
			}

			_channel?.Close();
			_channel?.Dispose();
			_channel = null;

			_connection?.Close();
			_connection?.Dispose();
			_connection = null;
		}
		catch (Exception ex)
		{
			_logger.LogDebug(ex, "Failed while resetting EventBus consumer connection.");
		}
	}

	public override void Dispose()
	{
		ResetConnection();
		base.Dispose();
	}
}
