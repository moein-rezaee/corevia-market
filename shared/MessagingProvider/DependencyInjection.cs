using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MessagingExtension.Abstractions;
using MessagingExtension.Core;
using MessagingExtension.Core.Options;
using MessagingExtension.Provider.RabbitMQ;

namespace MessagingExtension;

public static class DependencyInjection
{
	public static IServiceCollection AddMessagingExtension(this IServiceCollection services, IConfiguration configuration)
	{
		services.Configure<RabbitMqOptions>(opt =>
		{
			var configuredHost = configuration["RABBITMQ_HOST"];
			opt.IsConfigured = !string.IsNullOrWhiteSpace(configuredHost);
			opt.Host = configuredHost ?? opt.Host;
			opt.Port = configuration.GetValue<int?>("RABBITMQ_PORT") ?? opt.Port;
			opt.Username = configuration["RABBITMQ_USERNAME"];
			opt.Password = configuration["RABBITMQ_PASSWORD"];
			opt.VirtualHost = configuration["RABBITMQ_VHOST"] ?? opt.VirtualHost ?? "/";
			opt.ConnectionRetryCount = configuration.GetValue<int?>("RABBITMQ_CONNECTION_RETRY_COUNT") ?? 3;
			opt.ConnectionTimeoutSeconds = configuration.GetValue<int?>("RABBITMQ_CONNECTION_TIMEOUT_SECONDS") ?? 30;
		});
		services.AddSingleton<RabbitMqMessagingProvider>();

		services.Configure<DefaultProviderOptions>(o =>
		{
			o.DefaultProvider = configuration.GetValue<string>("Messaging:DefaultProvider")
		  ?? configuration.GetValue<string>("Messaging:Provider")
		  ?? "RabbitMQ";
		});

		// Factory and default provider must be Singleton to be consumed by EventBus (which is Singleton)
		// Register them regardless of installation style so Vault/Consul-loaded RabbitMQ settings
		// can be consumed consistently in package and container runtimes.
		services.AddSingleton<IMessagingProviderFactory, MessagingProviderFactory>();
		services.AddSingleton<IMessagingProvider, DefaultMessagingProvider>();

		return services;
	}
}
