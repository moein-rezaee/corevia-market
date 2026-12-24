using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using ServiceDiscoveryExtension.Abstractions;
using ServiceDiscoveryExtension.Core;

namespace ServiceDiscoveryExtension.Consul;

public sealed class ConsulServiceDiscoveryProvider(
    HttpClient httpClient,
    IOptions<ServiceDiscoveryOptions> options) : IServiceDiscoveryProvider
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly ServiceDiscoveryOptions _options = options.Value;

    public string Name => ServiceDiscoveryProviderKind.Consul;

    public async Task<ServiceEndpoint?> ResolveOneAsync(string serviceName, CancellationToken cancellationToken = default)
    {
        var all = await ResolveAllAsync(serviceName, cancellationToken);
        return all.FirstOrDefault();
    }

    public async Task<IReadOnlyCollection<ServiceEndpoint>> ResolveAllAsync(string serviceName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(serviceName))
        {
            throw new InvalidOperationException("ServiceDiscovery: serviceName is empty.");
        }

        var consul = _options.Consul;
        if (!consul.Enabled)
        {
            return Array.Empty<ServiceEndpoint>();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, BuildHealthPath(serviceName, consul.RequirePassing));
        if (!string.IsNullOrWhiteSpace(consul.Token))
        {
            request.Headers.TryAddWithoutValidation("X-Consul-Token", consul.Token);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return Array.Empty<ServiceEndpoint>();
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"ServiceDiscovery: consul query failed for '{serviceName}' with status {(int)response.StatusCode}. Body: {TrimForMessage(body)}");
        }

        var items = await response.Content.ReadFromJsonAsync<List<ConsulHealthServiceItem>>(cancellationToken: cancellationToken)
            ?? new List<ConsulHealthServiceItem>();

        var resolved = items
            .Select(ToEndpoint)
            .Where(x => !string.IsNullOrWhiteSpace(x.Address) && x.Port > 0)
            .ToList();

        var blockedNodeNames = new HashSet<string>(
            _options.Consul.BlockedNodeNames.Where(x => !string.IsNullOrWhiteSpace(x)),
            StringComparer.OrdinalIgnoreCase);

        if (blockedNodeNames.Count == 0)
        {
            return resolved;
        }

        var allowed = resolved
            .Where(x => string.IsNullOrWhiteSpace(x.NodeName) || !blockedNodeNames.Contains(x.NodeName))
            .ToList();

        if (allowed.Count > 0)
        {
            return allowed;
        }

        if (_options.Consul.RequireNonBlockedNode)
        {
            var blocked = string.Join(", ", blockedNodeNames.OrderBy(x => x));
            throw new InvalidOperationException(
                $"ServiceDiscovery: no endpoints for '{serviceName}' are outside blocked nodes [{blocked}].");
        }

        return resolved;
    }

    private static string BuildHealthPath(string serviceName, bool requirePassing)
    {
        var encoded = Uri.EscapeDataString(serviceName);
        return requirePassing
            ? $"v1/health/service/{encoded}?passing=true"
            : $"v1/health/service/{encoded}";
    }

    private static ServiceEndpoint ToEndpoint(ConsulHealthServiceItem item)
    {
        var address = string.IsNullOrWhiteSpace(item.Service.Address)
            ? item.Node.Address
            : item.Service.Address;

        var status = item.Checks.FirstOrDefault()?.Status ?? string.Empty;

        return new ServiceEndpoint
        {
            ServiceName = item.Service.Service ?? string.Empty,
            ServiceId = item.Service.Id,
            Address = address ?? string.Empty,
            Port = item.Service.Port,
            Status = status,
            Tags = (item.Service.Tags ?? new List<string>()).ToArray(),
            NodeName = item.Node.Node
        };
    }

    private static string TrimForMessage(string value)
    {
        const int max = 300;
        if (value.Length <= max)
        {
            return value;
        }

        return value[..max] + "...";
    }

    private sealed class ConsulHealthServiceItem
    {
        public ConsulNode Node { get; set; } = new();

        public ConsulService Service { get; set; } = new();

        public List<ConsulCheck> Checks { get; set; } = new();
    }

    private sealed class ConsulNode
    {
        public string? Node { get; set; }

        public string? Address { get; set; }
    }

    private sealed class ConsulService
    {
        public string? Id { get; set; }

        public string? Service { get; set; }

        public string? Address { get; set; }

        public int Port { get; set; }

        public List<string>? Tags { get; set; }
    }

    private sealed class ConsulCheck
    {
        public string? Status { get; set; }
    }
}
