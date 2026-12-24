using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MessagingExtension.Abstractions;
using MessagingExtension.Core;
using RabbitMQ.Client;

namespace MessagingExtension.Provider.RabbitMQ;

public class RabbitMqMessagingProvider(
	    IOptionsMonitor<RabbitMqOptions> optionsMonitor,
	    ILogger<RabbitMqMessagingProvider> logger) : IMessagingProvider, IDisposable
{
	private readonly IOptionsMonitor<RabbitMqOptions> _optionsMonitor = optionsMonitor;
	private readonly ILogger<RabbitMqMessagingProvider> _logger = logger;
	private IConnection? _connection;
	private IModel? _channel;
	private readonly object _lock = new();

	public async Task<MessagingResult> PublishAsync(MessagingMessage message, CancellationToken cancellationToken = default)
	{
		_logger.LogDebug("RabbitMQ provider invoked for exchange: {Exchange}, routingKey: {RoutingKey}", message.Exchange, message.RoutingKey);

		var options = _optionsMonitor.CurrentValue;
		if (!options.IsConfigured)
		{
			_logger.LogDebug("RabbitMQ is not configured for this deployment (RABBITMQ_HOST is unset); skipping publish for {Exchange}/{RoutingKey}.", message.Exchange, message.RoutingKey);
			return MessagingResult.Fail("RabbitMQ is not configured for this deployment");
		}

		if (options.IsIncomplete)
		{
			_logger.LogError(
				"RabbitMQ is partially configured (RABBITMQ_HOST={Host}) but RABBITMQ_USERNAME/RABBITMQ_PASSWORD are missing. " +
				"Complete the RabbitMQ secret in Vault/Consul before publishing can work.",
				options.Host);
			return MessagingResult.Fail("RabbitMQ configuration is incomplete: RABBITMQ_USERNAME/RABBITMQ_PASSWORD are missing");
		}

		try
		{
			EnsureConnection();

			if (_channel == null || !_channel.IsOpen)
			{
				return MessagingResult.Fail("Failed to establish RabbitMQ channel");
			}

			var body = Encoding.UTF8.GetBytes(message.Body);
			var properties = _channel.CreateBasicProperties();
			properties.Persistent = message.Persistent;
			properties.MessageId = string.IsNullOrWhiteSpace(message.MessageId)
				? Guid.NewGuid().ToString()
				: message.MessageId;

			if (message.Headers != null && message.Headers.Count > 0)
			{
				properties.Headers = message.Headers;
			}

			await Task.Run(() =>
			{
				_channel.BasicPublish(
		      exchange: message.Exchange,
		      routingKey: message.RoutingKey,
		      basicProperties: properties,
		      body: body);
			}, cancellationToken);

			_logger.LogInformation("Message published to RabbitMQ - Exchange: {Exchange}, RoutingKey: {RoutingKey}, MessageId: {MessageId}",
			    message.Exchange, message.RoutingKey, properties.MessageId);

			return MessagingResult.Ok(properties.MessageId);
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Error publishing message to RabbitMQ - Exchange: {Exchange}, RoutingKey: {RoutingKey}",
			    message.Exchange, message.RoutingKey);
			return MessagingResult.Fail($"RabbitMQ publish failed: {ex.Message}");
		}
	}

	private void EnsureConnection()
	{
		if (_connection != null && _connection.IsOpen && _channel != null && _channel.IsOpen)
		{
			return;
		}

		lock (_lock)
		{
			if (_connection != null && _connection.IsOpen && _channel != null && _channel.IsOpen)
			{
				return;
			}

			var options = _optionsMonitor.CurrentValue;
			_logger.LogDebug("Creating RabbitMQ connection to {Host}:{Port}", options.Host, options.Port);

			var factory = new ConnectionFactory
			{
				HostName = options.Host,
				Port = options.Port,
				VirtualHost = options.VirtualHost ?? "/",
				RequestedConnectionTimeout = TimeSpan.FromSeconds(options.ConnectionTimeoutSeconds),
				AutomaticRecoveryEnabled = true,
				NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
			};

			if (!string.IsNullOrWhiteSpace(options.Username))
			{
				factory.UserName = options.Username;
			}

			if (!string.IsNullOrWhiteSpace(options.Password))
			{
				factory.Password = options.Password;
			}

			try
			{
				_connection = factory.CreateConnection();
				_channel = _connection.CreateModel();
				_logger.LogInformation("Successfully connected to RabbitMQ at {Host}:{Port}", options.Host, options.Port);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Failed to connect to RabbitMQ at {Host}:{Port}", options.Host, options.Port);
				throw;
			}
		}
	}

	public void Dispose()
	{
		_channel?.Close();
		_channel?.Dispose();
		_connection?.Close();
		_connection?.Dispose();
		_logger.LogDebug("RabbitMQ connection disposed");
	}
}
