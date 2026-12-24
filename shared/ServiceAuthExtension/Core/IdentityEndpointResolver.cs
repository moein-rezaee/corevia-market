using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceAuthExtension.Core.Options;
using ServiceDiscoveryExtension.Abstractions;

namespace ServiceAuthExtension.Core;

public sealed class IdentityEndpointResolver(
    IOptions<ServiceAuthOptions> options,
    IServiceDiscoveryService? serviceDiscovery,
    ILogger<IdentityEndpointResolver> logger)
{
    private readonly ServiceAuthOptions _options = options.Value;
    private readonly IServiceDiscoveryService? _serviceDiscovery = serviceDiscovery;
    private readonly ILogger<IdentityEndpointResolver> _logger = logger;

    public async Task<string?> ResolveBaseUrlAsync(CancellationToken cancellationToken = default)
    {
        var discoveryNames = GetDiscoveryServiceNames(_options.IdentityDiscoveryServiceNames);

        if (_serviceDiscovery is not null && discoveryNames.Count > 0)
        {
            foreach (var serviceName in discoveryNames)
            {
                var endpoint = await _serviceDiscovery.ResolveOneAsync(serviceName, cancellationToken).ConfigureAwait(false);
                if (endpoint is not null && !string.IsNullOrWhiteSpace(endpoint.Address) && endpoint.Port > 0)
                {
                    return $"{_options.IdentityScheme}://{endpoint.Address}:{endpoint.Port}";
                }
            }

            _logger.LogWarning("Identity discovery returned no endpoint for configured service names '{ServiceNames}'.", string.Join(", ", discoveryNames));
        }

        if (!string.IsNullOrWhiteSpace(_options.IdentityBaseUrl))
        {
            return _options.IdentityBaseUrl;
        }

        return null;
    }

    private static IReadOnlyList<string> GetDiscoveryServiceNames(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
        {
            return Array.Empty<string>();
        }

        var items = new List<string>();
        foreach (var value in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!items.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                items.Add(value);
            }
        }

        return items;
    }
}
