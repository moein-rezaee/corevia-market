using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using HttpClientRestExtension;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Providers.Named;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ServiceAuthExtension;
using ServiceDiscoveryExtension;
using ServiceDiscoveryExtension.Abstractions;

namespace DidarSyncService.Infrastructure.Sepidar;

public static class DependencyInjection
{
    public static IServiceCollection AddSepidarProvider(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CatalogSyncOptions>(configuration.GetSection(CatalogSyncOptions.SectionName));

        services.AddHttpClientRestExtension(configuration);

        services.AddHttpClient("CatalogServiceRestClient", (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<CatalogSyncOptions>>().Value;
            var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()
                .CreateLogger("DidarSyncService.CatalogServiceDiscovery");
            var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Catalog", logger);

            client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(Math.Max(options.TimeoutSeconds, 1));
        }).AddServiceAuth();

        services.AddHttpClient("OrderServiceRestClient", (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DidarSyncOptions>>().Value.OrderDispatch;
            var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()
                .CreateLogger("DidarSyncService.OrderServiceDiscovery");
            var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Order", logger);

            client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(Math.Max(options.TimeoutSeconds, 1));
        }).AddServiceAuth();

        services.AddSingleton<IHttpRestClientProvider>(sp => new NamedHttpRestClientProvider(
            "CatalogService",
            "CatalogServiceRestClient",
            sp.GetRequiredService<IHttpClientFactory>(),
            defaultHeaders: null,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()));

        services.AddSingleton<IHttpRestClientProvider>(sp => new NamedHttpRestClientProvider(
            "OrderService",
            "OrderServiceRestClient",
            sp.GetRequiredService<IHttpClientFactory>(),
            defaultHeaders: null,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()));

        services.AddScoped<ISepidarProductSource, SepidarProductSource>();
        services.AddScoped<ISepidarOrderDispatcher, CatalogOrderDispatcher>();

        return services;
    }
}
