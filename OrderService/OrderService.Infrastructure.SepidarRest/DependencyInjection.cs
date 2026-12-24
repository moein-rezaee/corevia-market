using DataSyncExtension;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.Cache;
using OrderService.Infrastructure.Sepidar;
using OrderService.Infrastructure.Sepidar.Options;
using OrderService.Infrastructure.SepidarRest.SyncJobs;
using HttpClientRestExtension;
using HttpClientRestExtension.Core.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceDiscoveryExtension;
using ServiceDiscoveryExtension.Abstractions;
using ServiceAuthExtension;
using OrderService.Infrastructure.SepidarRest.AsyncSync;

namespace OrderService.Infrastructure.SepidarRest;

public static class DependencyInjection
{
    public static IServiceCollection AddSepidarRestProvider(this IServiceCollection services, IConfiguration configuration)
    {
        // Fallback BaseUrl from env or config
        var section = configuration.GetSection("Sepidar");
        var fallbackBaseUrl = configuration["SEPIDAR_BASE_URL"] ?? section["BaseUrl"];

        // Sepidar Options
        services.Configure<SepidarOptions>(opts =>
        {
            section.Bind(opts);
            if (!string.IsNullOrWhiteSpace(fallbackBaseUrl))
            {
                opts.BaseUrl = fallbackBaseUrl;
            }
        });

        // Configure HttpClientRest with Sepidar BaseUrl
        services.Configure<RestClientOptions>(opts =>
        {
            configuration.GetSection("HttpClientRest").Bind(opts);
            if (!string.IsNullOrWhiteSpace(fallbackBaseUrl))
            {
                opts.DefaultBaseUrl = fallbackBaseUrl;
            }
        });

        // HTTP Client with ServiceAuth handler for M2M authentication to SepidarGateway
        services.AddHttpClient("SepidarClient", (sp, client) =>
        {
            var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
            var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Sepidar");
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            }
        }).AddServiceAuth();

        // HTTP Client (legacy)
        services.AddHttpClientRestExtension(configuration);

        // Sepidar Client & Cache
        services.AddScoped<SepidarClient>();
        services.AddScoped<OrderDataCache>();
        services.Configure<OrderSepidarSyncOptions>(configuration.GetSection(OrderSepidarSyncOptions.SectionName));
        services.AddSingleton<IOrderSepidarSyncQueue, OrderSepidarSyncQueue>();
        services.AddHostedService<OrderSepidarSyncWorker>();

        // Repositories
        services.AddScoped<SepidarOrderRepository>();
        services.AddScoped<SepidarOrderQueryRepository>();
        services.AddScoped<IOrderRepository, AsyncSepidarOrderRepository>();
        services.AddScoped<IOrderQueryRepository, AsyncSepidarOrderQueryRepository>();

        // DataSync warmup job
        services.AddDataSyncJob<OrderCacheWarmupJob>();

        return services;
    }
}
