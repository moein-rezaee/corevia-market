using InvoiceService.Domain.Ports;
using InvoiceService.Infrastructure.SepidarDB.Data;
using InvoiceService.Infrastructure.SepidarDB.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SqlServerConnection;

namespace InvoiceService.Infrastructure.SepidarDB;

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
			configuration.GetSection("SepidarDb").Bind(opts);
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

		// Register Repositories
		services.AddScoped<SepidarDbWriteCoordinator>();
		services.AddScoped<IInvoiceRepository, SepidarDbInvoiceRepository>();
		services.AddScoped<IReceiptRepository, SepidarDbReceiptRepository>();
		services.AddScoped<SepidarDbPaymentNoticeAccountingRepository>();
		services.AddScoped<IPaymentNoticeAccountingRepository>(sp =>
			sp.GetRequiredService<SepidarDbPaymentNoticeAccountingRepository>());
		services.AddScoped<IInvoiceAccountingWorkflow>(sp =>
			sp.GetRequiredService<SepidarDbPaymentNoticeAccountingRepository>());

		return services;
	}
}
