using System.Net.Http.Json;
using System.Text.Json;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;

namespace InvoiceService.Infrastructure.Sepidar;

/// <summary>
/// Sepidar client with M2M authentication for InvoiceService
/// </summary>
public sealed class SepidarClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SepidarClient> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public SepidarClient(IHttpClientFactory httpClientFactory, ILogger<SepidarClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient("SepidarClient");
        _logger = logger;
    }

    public async Task<string> GetAsync(string path, IDictionary<string, string?>? query = null, CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(path, query);
        _logger.LogDebug("InvoiceService calling Sepidar GET {Path}", url);
        var response = await _httpClient.GetAsync(url, cancellationToken);
        return await ReadAsStringAsync(response, cancellationToken);
    }

    public async Task<string> PostAsync(string path, object body, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("InvoiceService calling Sepidar POST {Path}", path);
        var response = await _httpClient.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);
        return await ReadAsStringAsync(response, cancellationToken);
    }

    private async Task<string> ReadAsStringAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "InvoiceService Sepidar call failed with status {StatusCode}. Body: {BodySnippet}",
                (int)response.StatusCode,
                Slice(content));
            throw new HttpRequestFailedException(response.StatusCode, content);
        }

        return content;
    }

    private static string Slice(string? value, int maxLength = 512)
        => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : (value.Length <= maxLength ? value : value[..maxLength]);

    private static string BuildUrl(string path, IDictionary<string, string?>? query)
    {
        if (query is null || query.Count == 0)
            return path;

        var queryString = string.Join("&", query
            .Where(kv => !string.IsNullOrEmpty(kv.Value))
            .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}"));

        return string.IsNullOrEmpty(queryString) ? path : $"{path}?{queryString}";
    }
}
