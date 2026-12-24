namespace EventBus;

using EventBus.Abstractions;
using EventBus.Core;
using EventBus.Core.Options;
using EventBus.Core.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;

/// <summary>
/// Extension methods for registering EventBus services.
/// </summary>
public static class DependencyInjection
{
	/// <summary>
	/// Adds the EventBus extension to the service collection.
	/// Uses the MessagingProvider if available, otherwise falls back to in-memory.
	/// </summary>
	/// <param name="services">The service collection.</param>
	/// <param name="configuration">The configuration.</param>
	/// <returns>The service collection for chaining.</returns>
	public static IServiceCollection AddEventBusExtension(
	    this IServiceCollection services,
	    IConfiguration configuration)
	{
		var section = configuration.GetSection(EventBusOptions.SectionName);
		services.Configure<EventBusOptions>(options => section.Bind(options));

		services.TryAddSingleton<IEventAuthTokenProvider, NoOpEventAuthTokenProvider>();
		services.TryAddSingleton<IEventAuthTokenValidator, NoOpEventAuthTokenValidator>();
		services.AddSingleton<IEventBus, EventBusService>();
		services.AddSingleton<EventBusCircuitBreaker>();
		services.AddSingleton<EventMessagePublisher>();
		if (services.Any(x => x.ServiceType == typeof(IConnectionMultiplexer)))
		{
			services.TryAddSingleton<IEventReliabilityStore, RedisEventReliabilityStore>();
			services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, EventBusOutboxHostedService>());
		}

		// Always register the consumer hosted service once. It decides at runtime whether
		// consuming is enabled after the full configuration pipeline has been loaded.
		services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, EventBusConsumerHostedService>());

		return services;
	}

	/// <summary>
	/// Adds the EventBus extension with explicit in-memory mode.
	/// Useful for testing scenarios.
	/// </summary>
	/// <param name="services">The service collection.</param>
	/// <param name="configuration">The configuration.</param>
	/// <returns>The service collection for chaining.</returns>
	public static IServiceCollection AddInMemoryEventBus(
	    this IServiceCollection services,
	    IConfiguration configuration)
	{
		var section = configuration.GetSection(EventBusOptions.SectionName);
		services.Configure<EventBusOptions>(options => section.Bind(options));
		services.AddSingleton<IEventBus, InMemoryEventBus>();
		return services;
	}
}
