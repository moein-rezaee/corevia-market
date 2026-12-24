using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderService.Domain.Options;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.SepidarDB.Data;
using OrderService.Infrastructure.SepidarDB.Outbox;
using OrderService.Infrastructure.SepidarDB.Repositories;
using OrderService.Infrastructure.SepidarDB.Services;
using SqlServerConnection;

namespace OrderService.Infrastructure.SepidarDB;

public static class DependencyInjection
{
	public static IServiceCollection AddSepidarDbProvider(
	    this IServiceCollection services,
	    IConfiguration configuration)
	{
		// Build connection string from environment variables
		var host = configuration["SQLSERVER_HOST"] ?? "localhost";
		var port = configuration["SQLSERVER_PORT"] ?? "1433";
		var user = configuration["SQLSERVER_USER"];
		var password = configuration["SQLSERVER_PASSWORD"];
		var database = configuration["SQLSERVER_DB"] ?? "Sepidar01";

		var connectionString = SqlServerConnectionStringFactory.Build(host, port, database, user, password);

		// Configure SepidarDb Options
		services.Configure<SepidarDbOptions>(opts =>
		{
			configuration.GetSection("SepidarDb").Bind(opts);
			configuration.GetSection("ServiceProvider:SepidarDb").Bind(opts);
			opts.ConnectionString = connectionString;

			var providerName = configuration["SEPIDAR_PROVIDER_NAME"] ?? opts.ProviderName;
			if (!string.IsNullOrWhiteSpace(providerName))
			{
				opts.ProviderName = providerName;
			}
		});

		// Register DbContext
		services.AddDbContext<SepidarDbContext>(options =>
		{
			options.UseSqlServer(connectionString, sqlOptions =>
	        {
		        sqlOptions.CommandTimeout(
		configuration.GetValue<int?>("SepidarDb:CommandTimeoutSeconds") ?? 30);
		        sqlOptions.EnableRetryOnFailure(
		maxRetryCount: 3,
		maxRetryDelay: TimeSpan.FromSeconds(5),
		errorNumbersToAdd: null);
	        });
		});

		services.AddScoped<SepidarDbWriteCoordinator>();

		// Register repositories
		services.AddScoped<IOrderRepository, SepidarDbOrderRepository>();
		services.AddScoped<IOrderQueryRepository, SepidarDbOrderQueryRepository>();
		services.AddScoped<IQuotationCommissionBrokerRegistrar, SepidarDbQuotationCommissionBrokerRegistrar>();

		// Woo quotation-created durable event (see docs/specs/woo-quotation-receipt-flow.md,
		// Stage 5). Default off: SepidarDbOrderRepository's fast-path write,
		// the reconciliation pass, and the publisher's query loop all only
		// run when a customer explicitly enables it. The outbox lives in the
		// shared Corevia database - never Sepidar's, see AddCoreviaSharedDb below.
		services.Configure<WooQuotationEventOptions>(
			configuration.GetSection(WooQuotationEventOptions.SectionName));
		services.Configure<QuotationCommissionBrokerOptions>(
			configuration.GetSection(QuotationCommissionBrokerOptions.SectionName));
		services.AddCoreviaSharedDb(configuration);
		services.AddScoped<QuotationEventOutboxStore>();
		// Must be registered first: hosted services start in registration order, so
		// CoreviaShared exists before the publisher/reconciliation passes query it.
		services.AddHostedService<CoreviaSharedDatabaseInitializer>();
		services.AddHostedService<QuotationEventOutboxPublisherHostedService>();
		services.AddHostedService<WooQuotationOutboxReconciliationHostedService>();

		return services;
	}

	/// <summary>
	/// "CoreviaShared" - a general-purpose SQL Server database, separate from
	/// Sepidar's own (own connection, own data/log files, own recovery model
	/// set to SIMPLE at the infrastructure/deployment level, not by this
	/// application, since that is this database's own configuration to
	/// control). Not specific to the Woo outbox: any future Corevia-owned
	/// reliability table is meant to reuse this same database under its own
	/// schema (see QuotationEventOutboxDbContext's "WooOutbox" schema)
	/// instead of a new database being provisioned per feature. See
	/// docs/specs/woo-quotation-receipt-flow.md, Stage 5.
	/// </summary>
	private static IServiceCollection AddCoreviaSharedDb(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		var host = configuration["COREVIA_SHARED_SQLSERVER_HOST"] ?? configuration["SQLSERVER_HOST"] ?? "localhost";
		var port = configuration["COREVIA_SHARED_SQLSERVER_PORT"] ?? configuration["SQLSERVER_PORT"] ?? "1433";
		var user = configuration["COREVIA_SHARED_SQLSERVER_USER"];
		var password = configuration["COREVIA_SHARED_SQLSERVER_PASSWORD"];
		var database = configuration["COREVIA_SHARED_SQLSERVER_DB"] ?? "CoreviaShared";

		var connectionString = SqlServerConnectionStringFactory.Build(host, port, database, user, password);

		services.AddDbContext<QuotationEventOutboxDbContext>(dbOptions =>
		{
			dbOptions.UseSqlServer(connectionString, sqlOptions =>
			{
				sqlOptions.CommandTimeout(
					configuration.GetValue<int?>("WooQuotationEvent:OutboxCommandTimeoutSeconds") ?? 30);
				sqlOptions.EnableRetryOnFailure(
					maxRetryCount: 3,
					maxRetryDelay: TimeSpan.FromSeconds(5),
					errorNumbersToAdd: null);
			});
		});

		return services;
	}
}
