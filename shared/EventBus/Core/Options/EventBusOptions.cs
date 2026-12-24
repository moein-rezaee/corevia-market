namespace EventBus.Core.Options;

/// <summary>
/// Configuration options for the EventBus.
/// </summary>
public class EventBusOptions
{
	/// <summary>
	/// Configuration section name.
	/// </summary>
	public const string SectionName = "EventBus";

	/// <summary>
	/// Whether event publishing is enabled.
	/// </summary>
	public bool Enabled { get; set; } = true;

	/// <summary>
	/// Default exchange name for events.
	/// </summary>
	public string DefaultExchange { get; set; } = "onlineshop.events";

	/// <summary>
	/// Exchange type (direct, topic, fanout, headers).
	/// </summary>
	public string ExchangeType { get; set; } = "topic";

	/// <summary>
	/// Whether messages should be persisted.
	/// </summary>
	public bool PersistentMessages { get; set; } = true;

	/// <summary>
	/// Prefix for routing keys.
	/// </summary>
	public string RoutingKeyPrefix { get; set; } = "event";

	/// <summary>
	/// Maximum retry count for failed publishes.
	/// </summary>
	public int MaxRetryCount { get; set; } = 3;

	/// <summary>
	/// Delay between retries in milliseconds.
	/// </summary>
	public int RetryDelayMs { get; set; } = 1000;

	/// <summary>
	/// Enables the publisher circuit breaker. An open circuit rejects attempts
	/// until the cool-down expires instead of hammering the broker.
	/// </summary>
	public bool CircuitBreakerEnabled { get; set; } = true;

	/// <summary>Consecutive broker failures required to open the circuit.</summary>
	public int CircuitBreakerFailureThreshold { get; set; } = 3;

	/// <summary>How long an open circuit remains open before one probe is allowed.</summary>
	public int CircuitBreakerOpenSeconds { get; set; } = 30;

	/// <summary>Upper bound for exponential retry delay.</summary>
	public int RetryMaxDelayMs { get; set; } = 30000;

	/// <summary>Maximum random jitter added to each retry delay.</summary>
	public int RetryJitterMs { get; set; } = 250;

	/// <summary>Use exponential rather than linear retry delay.</summary>
	public bool RetryExponentialBackoff { get; set; } = true;

	/// <summary>
	/// Whether event consuming is enabled (RabbitMQ).
	/// </summary>
	public bool ConsumerEnabled { get; set; } = false;

	/// <summary>
	/// Queue name for consuming events. If not set, a default based on entry assembly is used.
	/// </summary>
	public string? ConsumerQueue { get; set; }

	/// <summary>
	/// Prefetch count for the consumer.
	/// </summary>
	public ushort ConsumerPrefetchCount { get; set; } = 10;

	/// <summary>
	/// Enables event authentication on publish/consume path.
	/// </summary>
	public bool AuthEnabled { get; set; } = false;

	/// <summary>
	/// When true and AuthEnabled is true, unauthenticated events are rejected.
	/// </summary>
	public bool RequireAuthToken { get; set; } = true;

	public bool InboxEnabled { get; set; } = false;
	public bool OutboxEnabled { get; set; } = false;
	public bool ReplyEnabled { get; set; } = false;
	public int InboxTtlMinutes { get; set; } = 1440;
	public int OutboxTtlMinutes { get; set; } = 1440;
	public int OutboxPollSeconds { get; set; } = 5;
	public int OutboxBatchSize { get; set; } = 20;
}
