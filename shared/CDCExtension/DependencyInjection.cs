using CDCExtension.Abstractions;
using CDCExtension.Core;
using CDCExtension.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CDCExtension;

/// <summary>
/// Extension methods for registering CDC services.
/// </summary>
public static class DependencyInjection
{
	/// <summary>
	/// Adds CDC extension services to the service collection.
	/// </summary>
	/// <param name="services">The service collection.</param>
	/// <param name="configuration">The configuration.</param>
	/// <param name="configureRegistry">Optional action to configure entity mappings.</param>
	/// <returns>The service collection for chaining.</returns>
	public static IServiceCollection AddCDCExtension(
	    this IServiceCollection services,
	    IConfiguration configuration,
	    Action<CDCEntityMappingRegistry>? configureRegistry = null)
	{
		// Bind options
		services.Configure<CDCOptions>(configuration.GetSection(CDCOptions.SectionName));

		// Create and configure registry
		var registry = new CDCEntityMappingRegistry();
		configureRegistry?.Invoke(registry);
		services.AddSingleton(registry);

		var sqlServerHost = configuration["SQLSERVER_HOST"];
		if (!string.IsNullOrWhiteSpace(sqlServerHost))
		{
			var provider = configuration[$"{CDCOptions.SectionName}:Provider"];
			if (string.Equals(provider, "ChangeTracking", StringComparison.OrdinalIgnoreCase))
			{
				services.TryAddSingleton<ICDCReader, SqlServerChangeTrackingReader>();
			}
			else
			{
				services.TryAddSingleton<ICDCReader, SqlServerCdcReader>();
			}
		}
		else
		{
			// Fallback reader for environments without SQL Server connectivity.
			services.TryAddSingleton<ICDCReader, DefaultCDCReader>();
		}

		// Add polling service
		services.AddHostedService<CDCPollingService>();

		return services;
	}

	/// <summary>
	/// Adds a CDC change handler for a specific entity type.
	/// </summary>
	/// <typeparam name="THandler">The handler type.</typeparam>
	/// <param name="services">The service collection.</param>
	/// <returns>The service collection for chaining.</returns>
	public static IServiceCollection AddCDCHandler<THandler>(this IServiceCollection services)
	    where THandler : class, ICDCChangeHandler
	{
		services.AddScoped<ICDCChangeHandler, THandler>();
		services.AddScoped<THandler>();
		return services;
	}

	/// <summary>
	/// Adds a CDC reader implementation.
	/// </summary>
	/// <typeparam name="TReader">The reader type.</typeparam>
	/// <param name="services">The service collection.</param>
	/// <returns>The service collection for chaining.</returns>
	public static IServiceCollection AddCDCReader<TReader>(this IServiceCollection services)
	    where TReader : class, ICDCReader
	{
		services.AddSingleton<ICDCReader, TReader>();
		return services;
	}
}
