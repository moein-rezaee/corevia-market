using System.Net;
using System.Text;
using System.Text.Json;
using ConfigCenterExtension.Abstractions;
using ConfigCenterExtension.Core;
using Microsoft.Extensions.Options;

namespace ConfigCenterExtension.Consul;

public class ConsulConfigProvider : IConfigProvider
{
    private readonly HttpClient _httpClient;
    private readonly ConfigCenterOptions _options;

    public ConsulConfigProvider(HttpClient httpClient, IOptions<ConfigCenterOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public string Name => ConfigProviderKind.Consul;

    public async Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default)
    {
        var endpoint = BuildKeyEndpoint(key, raw: true, recurse: false);
        using var request = CreateRequest(endpoint);
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, string>> GetByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var endpoint = BuildKeyEndpoint(prefix, raw: false, recurse: true);
        using var request = CreateRequest(endpoint);
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (!item.TryGetProperty("Key", out var keyElement))
            {
                continue;
            }

            var itemKey = keyElement.GetString();
            if (string.IsNullOrWhiteSpace(itemKey))
            {
                continue;
            }

            string value = string.Empty;
            if (item.TryGetProperty("Value", out var valueElement) && valueElement.ValueKind == JsonValueKind.String)
            {
                var encoded = valueElement.GetString();
                if (!string.IsNullOrWhiteSpace(encoded))
                {
                    value = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
                }
            }

            result[itemKey] = value;
        }

        return result;
    }

    private HttpRequestMessage CreateRequest(string endpoint)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        if (!string.IsNullOrWhiteSpace(_options.Consul.Token))
        {
            request.Headers.TryAddWithoutValidation("X-Consul-Token", _options.Consul.Token);
        }

        return request;
    }

    private string BuildKeyEndpoint(string key, bool raw, bool recurse)
    {
        var normalized = key.Trim('/');
        var prefix = _options.Consul.KeyPrefix.Trim('/');
        var fullKey = string.IsNullOrWhiteSpace(prefix) ? normalized : $"{prefix}/{normalized}";

        var query = new List<string>();
        if (raw)
        {
            query.Add("raw=true");
        }

        if (recurse)
        {
            query.Add("recurse=true");
        }

        return query.Count == 0
            ? $"/v1/kv/{fullKey}"
            : $"/v1/kv/{fullKey}?{string.Join("&", query)}";
    }
}
