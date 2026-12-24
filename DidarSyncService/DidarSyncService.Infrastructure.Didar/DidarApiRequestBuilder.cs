using System.Text;
using System.Text.Json;
using DidarSyncService.Application.Options;

namespace DidarSyncService.Infrastructure.Didar;

internal static class DidarApiRequestBuilder
{
    public static HttpRequestMessage CreateJsonPost(
        DidarApiOptions options,
        string endpoint,
        object payload,
        JsonSerializerOptions jsonOptions)
    {
        var request = Create(options, HttpMethod.Post, endpoint);
        request.Content = new StringContent(JsonSerializer.Serialize(payload, jsonOptions), Encoding.UTF8, "application/json");
        return request;
    }

    public static HttpRequestMessage Create(DidarApiOptions options, HttpMethod method, string endpoint)
    {
        return new HttpRequestMessage(method, AppendApiKey(endpoint, options));
    }

    public static object BuildSearchPayload(DidarApiOptions options, int from, int limit, object criteria)
    {
        return new Dictionary<string, object?>
        {
            [ResolveName(options.SearchFromField, "From")] = from,
            [ResolveName(options.SearchLimitField, "Limit")] = limit,
            [ResolveName(options.SearchCriteriaField, "Criteria")] = criteria
        };
    }

    public static string AppendApiKey(string endpoint, DidarApiOptions options)
    {
        var path = string.IsNullOrWhiteSpace(endpoint) ? string.Empty : endpoint.TrimStart('/');
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return path;
        }

        var queryName = ResolveName(options.ApiKeyQueryName, "apikey");
        var separator = path.Contains('?', StringComparison.Ordinal) ? "&" : "?";
        return $"{path}{separator}{Uri.EscapeDataString(queryName)}={Uri.EscapeDataString(options.ApiKey.Trim())}";
    }

    public static HttpRequestMessage Clone(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);
        foreach (var header in request.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (request.Content is not null)
        {
            var content = request.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            clone.Content = new StringContent(content, Encoding.UTF8, "application/json");
        }

        return clone;
    }

    private static string ResolveName(string? configured, string fallback)
    {
        return string.IsNullOrWhiteSpace(configured) ? fallback : configured.Trim();
    }
}
