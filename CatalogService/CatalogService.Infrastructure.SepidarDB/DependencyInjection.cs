using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.SepidarDB.Data;
using CatalogService.Infrastructure.SepidarDB.Repositories;
using CatalogService.Infrastructure.SepidarDB.Resilience;
using CatalogService.Infrastructure.SepidarDB.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SqlServerConnection;

namespace CatalogService.Infrastructure.SepidarDB;

public static class DependencyInjection
{
	public static IServiceCollection AddSepidarDbProvider(this IServiceCollection services, IConfiguration configuration)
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
			// "SepidarDb" (root) is legacy; "ServiceProvider:SepidarDb" is what the
			// actual Consul convention (service-provider/sepidar-db/...) produces and
			// what SepidarDbRetryOptions below already binds from - CommandTimeoutSeconds
			// itself was silently stuck at the 30s code default for any customer who only
			// ever set service-provider/sepidar-db/command-timeout-seconds (e.g. ItPaj's
			// configured 300s never took effect). Bind root first, then let the real
			// section override it, so both locations work and the correct one wins.
			configuration.GetSection("SepidarDb").Bind(opts);
			configuration.GetSection("ServiceProvider:SepidarDb").Bind(opts);
			opts.ConnectionString = connectionString;

			var providerName = configuration["SEPIDAR_PROVIDER_NAME"] ?? opts.ProviderName;
			if (!string.IsNullOrWhiteSpace(providerName))
			{
				opts.ProviderName = providerName;
			}
		});

		services.Configure<SepidarDbRetryOptions>(options =>
		{
			configuration.GetSection("ServiceProvider:SepidarDb:Retry").Bind(options);
		});

		services.AddSingleton<ISepidarDbRetryPolicy, SepidarDbRetryPolicy>();
		services.AddSingleton<SepidarDbConnectionGuard>();
		services.AddHostedService<SepidarDbStartupHostedService>();

		// Register DbContext
		services.AddDbContext<SepidarDbContext>(options =>
		{
			options.UseSqlServer(connectionString, sqlOptions =>
			{
				sqlOptions.CommandTimeout(
					configuration.GetValue<int?>("ServiceProvider:SepidarDb:CommandTimeoutSeconds")
					?? configuration.GetValue<int?>("SepidarDb:CommandTimeoutSeconds")
					?? 30);
				sqlOptions.EnableRetryOnFailure(
					maxRetryCount: 3,
					maxRetryDelay: TimeSpan.FromSeconds(5),
					errorNumbersToAdd: null);
			});

		});

		services.AddScoped<ICurrentFiscalYearResolver, CurrentFiscalYearResolver>();

		// Register Repositories
		services.AddScoped<IUnitRepository, SepidarDbUnitRepository>();
		services.AddScoped<ICurrencyRepository, SepidarDbCurrencyRepository>();
		services.AddScoped<IStockRepository, SepidarDbStockRepository>();
		services.AddScoped<ISaleTypeRepository, SepidarDbSaleTypeRepository>();
		services.AddScoped<IItemRepository, SepidarDbItemRepository>();
		services.AddScoped<IPriceRepository, SepidarDbPriceRepository>();

		return services;
	}
}
