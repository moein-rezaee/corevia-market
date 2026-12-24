using System.Text;
using System.Text.Json;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;

namespace HttpClientRestExtension.Providers.Named;

public sealed class NamedHttpRestClient(HttpClient httpClient, IDictionary<string, string>? defaultHeaders, ILogger logger) : IHttpRestClient
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly IDictionary<string, string>? _defaultHeaders = defaultHeaders;
    private readonly ILogger _logger = logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public Task<string> GetAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => SendAsync(HttpMethod.Get, path, null, headers, query, ct);
    public Task<string> PostAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => SendAsync(HttpMethod.Post, path, body, headers, query, ct);
    public Task<string> PutAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => SendAsync(HttpMethod.Put, path, body, headers, query, ct);
    public Task<string> PatchAsync(string path, object? body = null, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => SendAsync(HttpMethod.Patch, path, body, headers, query, ct);
    public Task<string> DeleteAsync(string path, IDictionary<string, string>? headers = null, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => SendAsync(HttpMethod.Delete, path, null, headers, query, ct);

    private async Task<string> SendAsync(HttpMethod method, string path, object? body, IDictionary<string, string>? headers, IDictionary<string, string?>? query, CancellationToken ct)
    {
        var url = BuildUrl(path, query);
        using var request = new HttpRequestMessage(method, url);
        ApplyHeaders(request, headers);

        if (body is not null)
        {
            var json = body is string s ? s : JsonSerializer.Serialize(body, JsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        _logger.LogDebug("HTTP {Method} {Url}", method, url);
        using var response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestFailedException(response.StatusCode, content);
        }
        return content;
    }

    private void ApplyHeaders(HttpRequestMessage request, IDictionary<string, string>? headers)
    {
        if (_defaultHeaders is not null)
        {
            foreach (var h in _defaultHeaders)
                request.Headers.TryAddWithoutValidation(h.Key, h.Value);
        }
        if (headers is null) return;
        foreach (var h in headers)
            request.Headers.TryAddWithoutValidation(h.Key, h.Value);
    }

    private static string BuildUrl(string path, IDictionary<string, string?>? query)
    {
        if (query is null || query.Count == 0) return path;
        var queryString = string.Join("&", query
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && kv.Value is not null)
            .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}"));
        return string.IsNullOrWhiteSpace(queryString) ? path : $"{path}?{queryString}";
    }
}
