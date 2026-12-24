using BasketService.Application.Options.Common;
using BasketService.Domain.Ports;
using BasketService.Infrastructure.ExternalServices;
using BasketService.Infrastructure.Postgres;
using BasketService.Infrastructure.Providers;
using CacheExtension;
using CacheExtension.Abstractions;
using HttpClientRestExtension;
using HttpClientRestExtension.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ServiceDiscoveryExtension;
using ServiceDiscoveryExtension.Abstractions;
using ServiceAuthExtension;

namespace BasketService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBasketInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database - Postgres provider
        services.AddPostgresProvider(configuration);

        services.AddHttpContextAccessor();

        // ServiceAuth for M2M token (calls IdentityService for tokens)
        services.AddServiceAuthExtension(configuration);

        // HTTP Client with M2M authentication
        services.AddHttpClientRestExtension(configuration);
        
        // Add ServiceAuth handler to the default HTTP client used by HttpClientRestExtension
        services.ConfigureAll<Microsoft.Extensions.Http.HttpClientFactoryOptions>(options =>
        {
            // This adds ServiceAuth to all HttpClients including the "Default" one used by IHttpRestClient
        });
        
        // Override the default HttpClient registration to include ServiceAuth
        services.AddHttpClient(RestClientProviderNames.Default)
            .AddServiceAuth();

        // Delivery Method Provider (local configuration-based)
        services.Configure<DeliveryMethodsOptions>(configuration.GetSection("DeliveryMethods"));
        services.AddScoped<IDeliveryMethodProvider, LocalDeliveryMethodProvider>();

        // Basket Expiration Options
        services.Configure<BasketExpirationOptions>(configuration.GetSection("BasketExpiration"));

        // Basket Limits Options (checkout constraints)
        services.Configure<BasketLimitsOptions>(configuration.GetSection("BasketLimits"));

        // Cache (Memory by default, Redis if configured via Cache:Providers:Redis or env vars)
        services.AddCacheExtension(configuration);

        // External Services configuration
        services.AddOptions<CatalogServiceOptions>()
            .Configure<IServiceDiscoveryService>((opts, discovery) =>
            {
                configuration.GetSection(CatalogServiceOptions.SectionName).Bind(opts);
                opts.BaseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Catalog");
            });
        services.Configure<CatalogCacheOptions>(configuration.GetSection("CatalogCache"));
        services.AddScoped<CatalogServiceClient>();
        services.AddScoped<ICatalogService>(sp =>
        {
            var inner = sp.GetRequiredService<CatalogServiceClient>();
            var cache = sp.GetRequiredService<ICacheService>();
            var options = sp.GetRequiredService<IOptions<CatalogCacheOptions>>();
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<CachedCatalogService>>();
            return new CachedCatalogService(inner, cache, options, logger);
        });

        services.AddOptions<CustomerServiceOptions>()
            .Configure<IServiceDiscoveryService>((opts, discovery) =>
            {
                configuration.GetSection(CustomerServiceOptions.SectionName).Bind(opts);
                opts.BaseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Customer");
            });
        services.AddScoped<ICustomerService, CustomerServiceClient>();

        services.AddOptions<OrderServiceOptions>()
            .Configure<IServiceDiscoveryService>((opts, discovery) =>
            {
                opts.BaseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Order");
            });
        services.AddScoped<IOrderService, OrderServiceClient>();

        services.AddOptions<PaymentServiceOptions>()
            .Configure<IServiceDiscoveryService>((opts, discovery) =>
            {
                opts.BaseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Payment");
            });
        services.AddScoped<IPaymentService, PaymentServiceClient>();

        return services;
    }
}
