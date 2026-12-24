using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using CustomerService.Infrastructure.Sepidar;
using HttpClientRestExtension;
using HttpClientRestExtension.Core.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ServiceDiscoveryExtension.Abstractions;
using ServiceAuthExtension;
using System.Collections.Generic;

namespace CustomerService.Infrastructure.SepidarRest;

public static class DependencyInjection
{
    public static IServiceCollection AddSepidarRestProvider(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("Sepidar");
        var configuredBaseUrl = configuration["SEPIDAR_BASE_URL"] ?? section["BaseUrl"];

        // Sepidar Options
        services.Configure<SepidarOptions>(opts =>
        {
            section.Bind(opts);
            if (!string.IsNullOrWhiteSpace(configuredBaseUrl))
            {
                opts.BaseUrl = configuredBaseUrl;
            }
        });

        // Configure HttpClientRest with configured fallback base URL.
        services.Configure<RestClientOptions>(opts =>
        {
            configuration.GetSection("HttpClientRest").Bind(opts);
            if (!string.IsNullOrWhiteSpace(configuredBaseUrl))
            {
                opts.DefaultBaseUrl = configuredBaseUrl;
            }
        });

        // ServiceAuth for M2M token (calls IdentityService)
        services.AddServiceAuthExtension(configuration);

        // HTTP Client with ServiceAuth handler for M2M authentication
        services.AddHttpClient("SepidarClient", (sp, client) =>
        {
            var logger = sp.GetService<ILoggerFactory>()?.CreateLogger("CustomerService.SepidarRest.Discovery");
            var baseUrl = ResolveSepidarBaseUrl(sp, configuration, section, configuredBaseUrl, logger);
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            }

            client.Timeout = TimeSpan.FromSeconds(Math.Max(
                1,
                section.GetValue<int?>(nameof(SepidarOptions.TimeoutSeconds)) ?? 30));
        }).AddServiceAuth();

        // HTTP Client (legacy - for cases not needing auth)
        services.AddHttpClientRestExtension(configuration);

        // Sepidar Client & Cache
        services.AddScoped<SepidarClient>();
        services.AddScoped<SepidarDataCache>();

        // Repositories
        services.AddScoped<ICustomerRepository, SepidarCustomerRepository>();
        services.AddScoped<ICustomerCategoryRepository, SepidarCustomerCategoryRepository>();
        services.AddScoped<ICustomerPhoneRepository, SepidarCustomerPhoneRepository>();
        services.AddScoped<ICustomerAddressRepository, SepidarCustomerAddressRepository>();
        services.AddScoped<ICityRepository, SepidarCityRepository>();
        services.AddScoped<IProvinceRepository, SepidarProvinceRepository>();
        services.AddScoped<ICountryRepository, SepidarCountryRepository>();

        return services;
    }

    private static string? ResolveSepidarBaseUrl(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        IConfigurationSection sepidarSection,
        string? configuredBaseUrl,
        ILogger? logger)
    {
        var discoverySection = configuration.GetSection("ServiceDiscovery:Services:Sepidar");
        var serviceNames = GetDiscoveryServiceNames(configuration, discoverySection, sepidarSection);
        var scheme = configuration["ServiceDiscovery:Services:Sepidar:Scheme"]
            ?? discoverySection["Scheme"]
            ?? configuration["Sepidar:DiscoveryScheme"]
            ?? sepidarSection["DiscoveryScheme"]
            ?? "http";

        try
        {
            var discovery = serviceProvider.GetService<IServiceDiscoveryService>();
            if (discovery is not null)
            {
                foreach (var serviceName in serviceNames)
                {
                    var endpoint = discovery.ResolveOneAsync(serviceName).GetAwaiter().GetResult();
                    if (endpoint is not null && !string.IsNullOrWhiteSpace(endpoint.Address) && endpoint.Port > 0)
                    {
                        return $"{scheme}://{endpoint.Address}:{endpoint.Port}";
                    }
                }

                logger?.LogWarning("Service discovery returned no endpoint for configured Sepidar service names '{ServiceNames}'. Falling back to configured Sepidar base URL.", string.Join(", ", serviceNames));
            }
            else
            {
                logger?.LogWarning("IServiceDiscoveryService is not available. Falling back to configured Sepidar base URL.");
            }
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Failed to resolve Sepidar endpoint from service discovery for configured Sepidar service names '{ServiceNames}'. Falling back to configured Sepidar base URL.", string.Join(", ", serviceNames));
        }

        return configuredBaseUrl;
    }

    private static IReadOnlyList<string> GetDiscoveryServiceNames(
        IConfiguration configuration,
        IConfigurationSection discoverySection,
        IConfigurationSection sepidarSection)
    {
        var names = new List<string>();

        AppendNames(names, configuration["ServiceDiscovery:Services:Sepidar:ServiceNames"]);
        AppendNames(names, discoverySection["ServiceNames"]);

        var configuredServiceName = configuration["ServiceDiscovery:Services:Sepidar:ServiceName"] ?? discoverySection["ServiceName"];
        AppendSingleName(names, configuredServiceName);

        // Backward-compatible read path while older Sepidar discovery keys are being migrated.
        AppendNames(names, configuration["Sepidar:DiscoveryServiceNames"]);
        AppendNames(names, sepidarSection["DiscoveryServiceNames"]);

        var primaryName = configuration["Sepidar:DiscoveryServiceName"] ?? sepidarSection["DiscoveryServiceName"];
        AppendSingleName(names, primaryName);

        // Backward-compatible fallback while services are migrated to standardized names.
        AppendSingleName(names, "sepidar-gateway");

        return names;
    }

    private static void AppendNames(List<string> names, string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
        {
            return;
        }

        foreach (var item in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            AppendSingleName(names, item);
        }
    }

    private static void AppendSingleName(List<string> names, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (!names.Contains(value, StringComparer.OrdinalIgnoreCase))
        {
            names.Add(value);
        }
    }
}
