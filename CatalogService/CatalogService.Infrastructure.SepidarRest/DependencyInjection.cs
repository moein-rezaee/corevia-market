using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using CatalogService.Infrastructure.Sepidar;
using HttpClientRestExtension;
using HttpClientRestExtension.Core.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceDiscoveryExtension;
using ServiceDiscoveryExtension.Abstractions;
using ServiceAuthExtension;

namespace CatalogService.Infrastructure.SepidarRest;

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

        // ServiceAuth for M2M token (calls IdentityService)
        services.AddServiceAuthExtension(configuration);

        // HTTP Client with ServiceAuth handler for M2M authentication
        services.AddHttpClient("SepidarClient", (sp, client) =>
        {
            var logger = sp.GetService<Microsoft.Extensions.Logging.ILoggerFactory>()?.CreateLogger("SepidarClient");
            var discovery = sp.GetRequiredService<ServiceDiscoveryExtension.Abstractions.IServiceDiscoveryService>();
            var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Sepidar", logger);
            client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(Math.Max(
                1,
                section.GetValue<int?>(nameof(SepidarOptions.TimeoutSeconds)) ?? 120));
        }).AddServiceAuth();

        // HTTP Client (legacy - for cases not needing auth)
        services.AddHttpClientRestExtension(configuration);

        // Sepidar Client & Cache
        services.AddScoped<SepidarClient>();
        services.AddScoped<CatalogDataCache>();

        // Repositories
        services.AddScoped<IItemRepository, SepidarItemRepository>();
        services.AddScoped<IUnitRepository, SepidarUnitRepository>();
        services.AddScoped<ICurrencyRepository, SepidarCurrencyRepository>();
        services.AddScoped<ISaleTypeRepository, SepidarSaleTypeRepository>();
        services.AddScoped<IPriceRepository, SepidarPriceRepository>();
        services.AddScoped<IStockRepository, SepidarStockRepository>();

        return services;
    }

    // حذف شد: ResolveServiceBaseUrl و GetServiceNames
}
