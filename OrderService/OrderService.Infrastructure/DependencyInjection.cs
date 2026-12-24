using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BusinessIdExtension;
using BusinessIdExtension.Abstractions;
using Microsoft.Extensions.Options;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.CustomerResolver;
using OrderService.Infrastructure.CatalogResolver;
using OrderService.Infrastructure.Sepidar.Options;
using OrderService.Infrastructure.SepidarRest;
using OrderService.Infrastructure.SepidarDB;
using OrderService.Application.Features.Orders.Commands.Create;
using ProviderPolicyExtension;
using ProviderPolicyExtension.Abstractions;
using ServiceAuthExtension;
using HttpClientRestExtension;
using HttpClientRestExtension.Abstractions;
using ServiceDiscoveryExtension;
using ServiceDiscoveryExtension.Abstractions;
using HttpClientRestExtension.Providers.Named;

namespace OrderService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // انتخاب پروایدر بر اساس تنظیمات
        var provider = configuration["ServiceProvider:DefaultProvider"]
                       ?? Environment.GetEnvironmentVariable("SERVICE_PROVIDER")
                       ?? "SepidarRest";
        var useSepidarDb = provider.Equals("SepidarDB", StringComparison.OrdinalIgnoreCase)
                           || provider.Equals("DB", StringComparison.OrdinalIgnoreCase);


        if (useSepidarDb)
        {
            services.AddSepidarDbProvider(configuration);
        }
        else
        {
            services.AddSepidarRestProvider(configuration);
        }

        // تنظیمات سرویس‌اختصاصی
        services.Configure<SepidarOptions>(options =>
        {
            options.ProviderName = configuration["SEPIDAR_PROVIDER_NAME"] ?? options.ProviderName;
        });

        // Item C (docs/specs/sepidardb-provider-development-roadmap.md): persisted,
        // Redis-backed order-creation idempotency. Default off, provider-independent -
        // see OrderIdempotencyOptions for why this deliberately does not gate on
        // SepidarDB/SepidarRest. AddCacheExtension is already registered before
        // AddOrderInfrastructure in Program.cs.
        services.Configure<OrderIdempotencyOptions>(
            configuration.GetSection(OrderIdempotencyOptions.SectionName));

        services.AddProviderPolicyExtension(configuration);
        services.AddBusinessIdExtension(configuration);

        services.AddScoped<IBusinessIdEncoder>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<SepidarOptions>>().Value;
            var policy = sp.GetRequiredService<IProviderPolicy>();
            policy.EnsureProvider(opts.ProviderName);
            var factory = sp.GetRequiredService<IBusinessIdFactory>();
            return factory.Create(opts.ProviderName);
        });

        // ServiceAuth for M2M authentication
        services.AddServiceAuthExtension(configuration);

        // ── HttpClientRestExtension ─────────────────────────────────────
        // Ensure the base extension is registered (idempotent — skips if already added by SepidarRest)
        services.AddHttpClientRestExtension(configuration);


        // ── CatalogService REST client (M2M auth via ServiceAuth handler) ──
        services.Configure<CatalogResolverOptions>(configuration.GetSection(CatalogResolverOptions.SectionName));

        services.AddHttpClient("CatalogServiceRestClient", (sp, client) =>
        {
            var catalogOptions = sp.GetRequiredService<IOptions<CatalogResolverOptions>>().Value;
            var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
            var catalogBaseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Catalog");
            if (!string.IsNullOrWhiteSpace(catalogBaseUrl))
            {
                client.BaseAddress = new Uri(catalogBaseUrl.TrimEnd('/') + "/");
            }
            client.Timeout = TimeSpan.FromSeconds(Math.Max(catalogOptions.TimeoutSeconds, 1));
        })
        .AddServiceAuth();

        services.AddSingleton<IHttpRestClientProvider>(sp =>
            new NamedHttpRestClientProvider(
                "CatalogService",
                "CatalogServiceRestClient",
                sp.GetRequiredService<IHttpClientFactory>(),
                defaultHeaders: null,
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()));

        // ── CustomerService REST client (M2M auth via ServiceAuth handler) ──
        services.Configure<CustomerResolverOptions>(configuration.GetSection(CustomerResolverOptions.SectionName));

        services.AddHttpClient("CustomerServiceRestClient", (sp, client) =>
        {
            var custOptions = sp.GetRequiredService<IOptions<CustomerResolverOptions>>().Value;
            var discovery = sp.GetRequiredService<IServiceDiscoveryService>();
            var baseUrl = discovery.ResolveBaseUrlOrThrow(configuration, "Customer");
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            }
            client.Timeout = TimeSpan.FromSeconds(custOptions.TimeoutSeconds);
        })
        .AddServiceAuth();

        services.AddSingleton<IHttpRestClientProvider>(sp =>
            new NamedHttpRestClientProvider(
                "CustomerService",
                "CustomerServiceRestClient",
                sp.GetRequiredService<IHttpClientFactory>(),
                defaultHeaders: null,
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()));

        // ── Register resolvers using IHttpRestClientFactory ──────────────
        services.AddScoped<ICustomerResolver>(sp =>
        {
            var factory = sp.GetRequiredService<IHttpRestClientFactory>();
            var restClient = factory.Get("CustomerService");
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<HttpCustomerResolver>>();
            return new HttpCustomerResolver(restClient, logger);
        });

        services.AddScoped<ICatalogResolver>(sp =>
        {
            var factory = sp.GetRequiredService<IHttpRestClientFactory>();
            var restClient = factory.Get("CatalogService");
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<HttpCatalogResolver>>();
            return new HttpCatalogResolver(restClient, logger);
        });

        return services;
    }
}
