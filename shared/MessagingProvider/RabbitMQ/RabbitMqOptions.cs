namespace MessagingExtension.Provider.RabbitMQ;

public class RabbitMqOptions
{
	public string Host { get; set; } = "localhost";
	public int Port { get; set; } = 5672;
	public string? Username { get; set; }
	public string? Password { get; set; }
	public string? VirtualHost { get; set; } = "/";
	public int ConnectionRetryCount { get; set; } = 3;
	public int ConnectionTimeoutSeconds { get; set; } = 30;

	/// <summary>
	/// True only when RABBITMQ_HOST was actually present in configuration (Consul/Vault/.env),
	/// as opposed to <see cref="Host"/> falling back to its "localhost" code default. Deployments
	/// that never configure RabbitMQ at all (e.g. no consumer needs it) must stay silently idle;
	/// deployments that configure the host but leave credentials incomplete must fail loudly
	/// instead of retrying forever against "localhost" or an unauthenticated broker.
	/// </summary>
	public bool IsConfigured { get; set; }

	/// <summary>
	/// True when <see cref="IsConfigured"/> is true but <see cref="Username"/> or
	/// <see cref="Password"/> is missing -- someone turned RabbitMQ on for this deployment but
	/// the secret store was never completed.
	/// </summary>
	public bool IsIncomplete =>
		IsConfigured && (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password));
}
