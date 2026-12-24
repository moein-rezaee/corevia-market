using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using ServiceDiscoveryExtension.Abstractions;
using ServiceDiscoveryExtension.Core;

namespace ServiceDiscoveryExtension;

public static class ServiceDiscoveryServiceExtensions
{
    /// <summary>
    /// Resolves the base URL for a dependency using discovery-first, then environment/config fallback, otherwise throws and logs error.
    /// </summary>
    /// <param name="discovery">The service discovery service.</param>
    /// <param name="configuration">The configuration source.</param>
    /// <param name="dependency">The logical dependency name (e.g. "Catalog").</param>
    /// <param name="logger">Logger for error reporting.</param>
    /// <returns>Base URL string.</returns>
    /// <exception cref="InvalidOperationException">If no endpoint or fallback is found.</exception>
    public static string ResolveBaseUrlOrThrow(
        this IServiceDiscoveryService discovery,
        IConfiguration configuration,
        string dependency,
        ILogger? logger = null)
    {
        var serviceNames = GetServiceNames(configuration, dependency);
        var scheme = configuration[$"ServiceDiscovery:Services:{dependency}:Scheme"] ?? "http";
        foreach (var serviceName in serviceNames)
        {
            var endpoint = discovery.ResolveOneAsync(serviceName).GetAwaiter().GetResult();
            if (endpoint is not null && !string.IsNullOrWhiteSpace(endpoint.Address) && endpoint.Port > 0)
            {
                if (IsLoopbackEndpoint(endpoint.Address))
                {
                    logger?.LogWarning(
                        "ServiceDiscovery: Ignoring loopback endpoint for '{Dependency}' service '{ServiceName}': {Address}:{Port}",
                        dependency,
                        serviceName,
                        endpoint.Address,
                        endpoint.Port);
                    continue;
                }

                return $"{scheme}://{endpoint.Address}:{endpoint.Port}";
            }
        }
        // Fallback to env/appsettings
        var fallbackUrl = configuration[$"{dependency.ToUpperInvariant()}_BASE_URL"]
                         ?? configuration[$"{dependency}Service:BaseUrl"]
                         ?? configuration[$"{dependency}:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(fallbackUrl))
        {
            logger?.LogWarning("ServiceDiscovery: Could not resolve endpoint for '{Dependency}'. Using fallback base-url: {BaseUrl}", dependency, fallbackUrl);
            return fallbackUrl;
        }
        var msg = $"No endpoint or fallback base-url could be resolved for dependency '{dependency}'. ServiceNames: [{string.Join(", ", serviceNames)}]";
        logger?.LogError(msg);
        throw new InvalidOperationException(msg);
    }

    private static IReadOnlyList<string> GetServiceNames(IConfiguration configuration, string dependency)
    {
        var list = new List<string>();
        AppendNames(list, configuration[$"ServiceDiscovery:Services:{dependency}:ServiceNames"]);
        AppendSingle(list, configuration[$"ServiceDiscovery:Services:{dependency}:ServiceName"]);
        return list.Count > 0 ? list : new List<string> { dependency };
    }

    private static void AppendNames(List<string> target, string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return;
        foreach (var item in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            AppendSingle(target, item);
        }
    }

    private static void AppendSingle(List<string> target, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        if (!target.Contains(value, StringComparer.OrdinalIgnoreCase))
        {
            target.Add(value);
        }
    }

    private static bool IsLoopbackEndpoint(string address)
    {
        if (string.Equals(address, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return IPAddress.TryParse(address, out var parsed) && IPAddress.IsLoopback(parsed);
    }
}
