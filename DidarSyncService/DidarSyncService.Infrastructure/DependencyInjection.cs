using DidarSyncService.Application.Contracts;
using DidarSyncService.Infrastructure.Cleanup;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Data;
using DidarSyncService.Infrastructure.Didar;
using DidarSyncService.Infrastructure.Outbox;
using DidarSyncService.Infrastructure.Repositories;
using DidarSyncService.Infrastructure.Sepidar;
using DidarSyncService.Infrastructure.Startup;
using DidarSyncService.Infrastructure.SyncJobs;
using DataSyncExtension;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SqlServerConnection;

namespace DidarSyncService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDidarSyncInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ConfigureDatabase(services, configuration);
        ConfigureRepositories(services);
        ConfigureSyncJobs(services);

        services.AddDidarProvider(configuration);
        services.AddSepidarProvider(configuration);

        return services;
    }

    private static void ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
    {
        var provider = (configuration["DidarSyncDb:Provider"] ?? configuration["DB_PROVIDER"] ?? "postgres")
            .Trim()
            .ToLowerInvariant();

        if (provider.Contains("sqlserver", StringComparison.Ordinal) || provider == "sql")
        {
            var host = configuration["SQLSERVER_HOST"] ?? "localhost";
            var port = configuration["SQLSERVER_PORT"] ?? "1433";
            var user = configuration["SQLSERVER_USER"];
            var password = configuration["SQLSERVER_PASSWORD"] ?? configuration["MSSQL_SA_PASSWORD"];
            var database = configuration["SQLSERVER_DB"] ?? "didarsyncdb";

            var connectionString = SqlServerConnectionStringFactory.Build(host, port, database, user, password);
            services.AddDbContextPool<DidarSyncDbContext>(options =>
                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    sqlOptions.CommandTimeout(configuration.GetValue<int?>("DidarSyncDb:CommandTimeoutSeconds") ?? 30);
                    sqlOptions.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
                }));

            return;
        }

        var pgHost = configuration["POSTGRES_HOST"] ?? "localhost";
        var pgPort = configuration["POSTGRES_PORT"] ?? "5432";
        var pgUser = configuration["POSTGRES_USER"] ?? "postgres";
        var pgPassword = configuration["POSTGRES_PASSWORD"];
        var pgDatabase = configuration["POSTGRES_DB"] ?? "didarsyncdb";

        if (string.IsNullOrWhiteSpace(pgPassword))
        {
            throw new InvalidOperationException("PostgreSQL password not found. Please set POSTGRES_PASSWORD.");
        }

        var pgConnectionString = $"Host={pgHost};Port={pgPort};Database={pgDatabase};Username={pgUser};Password={pgPassword};";
        services.AddDbContextPool<DidarSyncDbContext>(options =>
            options.UseNpgsql(pgConnectionString, npgsql =>
            {
                npgsql.CommandTimeout(configuration.GetValue<int?>("DidarSyncDb:CommandTimeoutSeconds") ?? 30);
                npgsql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null);
            }));
    }

    private static void ConfigureRepositories(IServiceCollection services)
    {
        services.AddScoped<IProductSnapshotRepository, ProductSnapshotRepository>();
        services.AddScoped<IProductProjectionRepository, ProductProjectionRepository>();
        services.AddScoped<IProductSyncHistoryRepository, ProductSyncHistoryRepository>();
        services.AddScoped<IOrderSyncHistoryRepository, OrderSyncHistoryRepository>();
        services.AddScoped<IWebhookHistoryRepository, WebhookHistoryRepository>();
        services.AddScoped<ISyncOutboxRepository, SyncOutboxRepository>();
        services.AddScoped<ISyncCursorRepository, SyncCursorRepository>();
    }

    private static void ConfigureSyncJobs(IServiceCollection services)
    {
        services.AddScoped<IProductSnapshotBuilder, ProductSnapshotBuilder>();
        services.AddScoped<IProductSnapshotSyncRunner, DidarProductSnapshotSyncRunner>();
        services.AddScoped<IDidarProductSyncOrchestrator, DidarProductSyncOrchestrator>();
        services.AddScoped<IDidarOrderSyncOrchestrator, DidarOrderSyncOrchestrator>();
        services.AddScoped<DidarSyncDbInitializer>();
        services.AddScoped<DidarSyncStartupDependencyInitializer>();
        services.AddDataSyncJob<DidarInitialProductSyncJob>();
        services.AddDataSyncJob<DidarOrderSyncJob>();
        services.AddHostedService<DidarProductSnapshotDailyHostedService>();
        services.AddHostedService<DidarSyncOutboxHostedService>();
        services.AddHostedService<DidarSyncRetentionCleanupHostedService>();
    }
}
