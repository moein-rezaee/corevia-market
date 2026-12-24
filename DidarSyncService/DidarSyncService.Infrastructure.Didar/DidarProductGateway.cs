using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Ports;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.Didar;

internal sealed class DidarProductGateway(
    IHttpClientFactory httpClientFactory,
    IOptions<DidarApiOptions> options,
    ILogger<DidarProductGateway> logger) : IDidarProductGateway
{
    private const string DefaultUnitTitle = "عدد";

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly DidarApiOptions _options = options.Value;
    private readonly ILogger<DidarProductGateway> _logger = logger;
    private DateTimeOffset _lastRequestAt = DateTimeOffset.MinValue;

    public async Task<DidarProductLookupResult?> FindProductByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var criteria = BuildProductLookupCriteria(code.Trim());
        var payload = DidarApiRequestBuilder.BuildSearchPayload(_options, from: 0, limit: 1, criteria);
        using var request = DidarApiRequestBuilder.CreateJsonPost(
            _options,
            ResolveEndpoint(_options.ProductSearchEndpoint, "api/product/search"),
            payload,
            JsonOptions);
        using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Didar product search returned {StatusCode} for code {Code}: {Body}",
                (int)response.StatusCode,
                code,
                Truncate(json));
            response.EnsureSuccessStatusCode();
        }

        return ParseLookupResult(code, json);
    }

    public Task<DidarProductUpsertResult> CreateProductAsync(
        DidarProductSyncInput input,
        CancellationToken cancellationToken = default)
    {
        var endpoint = ResolveEndpoint(_options.ProductSaveEndpoint, "api/product/save");
        return SendUpsertAsync(HttpMethod.Post, endpoint, input, cancellationToken);
    }

    public Task<DidarProductUpsertResult> UpdateProductAsync(
        string didarProductId,
        DidarProductSyncInput input,
        CancellationToken cancellationToken = default)
    {
        var endpoint = ResolveProductUpdateEndpoint(didarProductId);

        return SendUpsertAsync(HttpMethod.Post, endpoint, input, cancellationToken, didarProductId);
    }

    private async Task<DidarProductUpsertResult> SendUpsertAsync(
        HttpMethod method,
        string path,
        DidarProductSyncInput input,
        CancellationToken cancellationToken,
        string? didarProductId = null)
    {
        var productPayload = BuildProductPayload(input, didarProductId);
        var requestPayload = JsonSerializer.Serialize(productPayload, JsonOptions);
        using var request = DidarApiRequestBuilder.Create(_options, method, path);
        request.Content = new StringContent(requestPayload, Encoding.UTF8, "application/json");

        using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        var responsePayload = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Didar product upsert returned {StatusCode} for code {Code}: {Body}",
                (int)response.StatusCode,
                input.Code,
                Truncate(responsePayload));
            throw new DidarProductUpsertException(
                response.StatusCode,
                requestPayload,
                responsePayload,
                $"Didar product upsert returned {(int)response.StatusCode} ({response.StatusCode}).");
        }

        didarProductId = ParseProductId(responsePayload) ?? didarProductId ?? input.Code;
        return new DidarProductUpsertResult(didarProductId, requestPayload, responsePayload);
    }

    private string ResolveProductUpdateEndpoint(string didarProductId)
    {
        var escapedId = Uri.EscapeDataString(didarProductId.Trim());
        var endpoint = ResolveEndpoint(_options.ProductUpdateEndpoint, "api/product/save/{id}");
        if (!endpoint.Contains("{id}", StringComparison.OrdinalIgnoreCase))
        {
            endpoint = $"{endpoint.TrimEnd('/')}/{{id}}";
        }

        return endpoint.Replace("{id}", escapedId, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await ApplyRateLimitAsync(cancellationToken).ConfigureAwait(false);

        var retryCount = Math.Clamp(_options.RetryCount, 0, 5);
        for (var attempt = 1; ; attempt++)
        {
            var response = await _httpClientFactory.CreateClient("DidarApi")
                .SendAsync(DidarApiRequestBuilder.Clone(request), cancellationToken)
                .ConfigureAwait(false);

            if (!ShouldRetry(response.StatusCode) || attempt > retryCount)
            {
                return response;
            }

            response.Dispose();
            var delay = TimeSpan.FromMilliseconds(250 * attempt);
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ApplyRateLimitAsync(CancellationToken cancellationToken)
    {
        if (_options.RateLimitPerMinute <= 0)
        {
            return;
        }

        var minimumDelay = TimeSpan.FromMinutes(1) / _options.RateLimitPerMinute;
        var elapsed = DateTimeOffset.UtcNow - _lastRequestAt;
        if (elapsed < minimumDelay)
        {
            await Task.Delay(minimumDelay - elapsed, cancellationToken).ConfigureAwait(false);
        }

        _lastRequestAt = DateTimeOffset.UtcNow;
    }

    private static bool ShouldRetry(HttpStatusCode statusCode)
    {
        var numeric = (int)statusCode;
        return statusCode == HttpStatusCode.TooManyRequests || numeric >= 500;
    }

    private static object BuildProductLookupCriteria(string code)
    {
        return new Dictionary<string, object?>
        {
            ["Code"] = code,
            ["SKU"] = code,
            ["ProductCode"] = code,
            ["Keywords"] = code
        };
    }

    private Dictionary<string, object?> BuildProductPayload(DidarProductSyncInput input, string? didarProductId)
    {
        var product = new Dictionary<string, object?>
        {
            ["Title"] = input.Title.Trim(),
            ["Code"] = input.Code.Trim(),
            ["Unit"] = ResolveUnitTitle(input.UnitTitle),
            ["UnitPrice"] = NormalizeUnitPrice(input.RegularPrice),
            ["IsActive"] = input.IsActive
        };

        product["Description"] = ResolveDescription(input);

        if (!string.IsNullOrWhiteSpace(didarProductId))
        {
            product["Id"] = didarProductId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(_options.DefaultProductCategoryId))
        {
            product["ProductCategoryId"] = _options.DefaultProductCategoryId.Trim();
        }

        return new Dictionary<string, object?>
        {
            ["Product"] = product
        };
    }

    private static string ResolveUnitTitle(string? unitTitle)
    {
        return string.IsNullOrWhiteSpace(unitTitle)
            ? DefaultUnitTitle
            : unitTitle.Trim();
    }

    private static string ResolveDescription(DidarProductSyncInput input)
    {
        return string.IsNullOrWhiteSpace(input.Description)
            ? input.Title.Trim()
            : input.Description.Trim();
    }

    private static long NormalizeUnitPrice(decimal value)
    {
        var rounded = decimal.Round(value, 0, MidpointRounding.AwayFromZero);
        return decimal.ToInt64(rounded);
    }

    private static DidarProductLookupResult? ParseLookupResult(string code, string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using var doc = JsonDocument.Parse(json);
        if (!TryResolveMatchingProductElement(code, DidarApiEnvelopeParser.ResolveResponse(doc.RootElement), out var product))
        {
            return null;
        }

        if (product.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return null;
        }

        var id = TryGetString(product, "id")
            ?? TryGetString(product, "Id")
            ?? TryGetString(product, "didarProductId")
            ?? TryGetString(product, "productId")
            ?? TryGetString(product, "ProductId");

        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var resolvedCode = TryGetString(product, "code")
            ?? TryGetString(product, "Code")
            ?? TryGetString(product, "sku")
            ?? TryGetString(product, "Sku")
            ?? TryGetString(product, "SKU")
            ?? TryGetString(product, "productCode")
            ?? TryGetString(product, "ProductCode")
            ?? code;

        if (!IsExactCodeMatch(code, resolvedCode))
        {
            return null;
        }

        var title = TryGetString(product, "title")
            ?? TryGetString(product, "Title")
            ?? TryGetString(product, "name")
            ?? TryGetString(product, "Name");

        return new DidarProductLookupResult(id, resolvedCode, title, product.GetRawText());
    }

    private static string? ParseProductId(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using var doc = JsonDocument.Parse(json);
        var product = ResolveProductElement(DidarApiEnvelopeParser.ResolveResponse(doc.RootElement));
        return TryGetString(product, "id")
            ?? TryGetString(product, "Id")
            ?? TryGetString(product, "didarProductId")
            ?? TryGetString(product, "productId")
            ?? TryGetString(product, "ProductId");
    }

    private static bool TryResolveMatchingProductElement(string code, JsonElement root, out JsonElement product)
    {
        product = default;

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
            {
                if (TryResolveMatchingProductElement(code, item, out product))
                {
                    return true;
                }
            }

            return false;
        }

        if (root.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (root.TryGetProperty("data", out var data) && TryResolveMatchingProductElement(code, data, out product))
        {
            return true;
        }

        if (root.TryGetProperty("Response", out var response) && TryResolveMatchingProductElement(code, response, out product))
        {
            return true;
        }

        if (root.TryGetProperty("List", out var list) && TryResolveMatchingProductElement(code, list, out product))
        {
            return true;
        }

        if (root.TryGetProperty("items", out var items) && TryResolveMatchingProductElement(code, items, out product))
        {
            return true;
        }

        if ((root.TryGetProperty("Product", out var wrappedProduct) || root.TryGetProperty("product", out wrappedProduct)) &&
            TryResolveMatchingProductElement(code, wrappedProduct, out product))
        {
            return true;
        }

        var resolvedCode = TryGetString(root, "code")
            ?? TryGetString(root, "Code")
            ?? TryGetString(root, "sku")
            ?? TryGetString(root, "Sku")
            ?? TryGetString(root, "SKU")
            ?? TryGetString(root, "productCode")
            ?? TryGetString(root, "ProductCode");

        if (!IsExactCodeMatch(code, resolvedCode))
        {
            return false;
        }

        product = root;
        return true;
    }

    private static bool IsExactCodeMatch(string expected, string? actual)
    {
        return !string.IsNullOrWhiteSpace(actual) &&
            string.Equals(expected.Trim(), actual.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static JsonElement ResolveProductElement(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root.EnumerateArray().FirstOrDefault();
        }

        if (root.TryGetProperty("data", out var data))
        {
            return ResolveProductElement(data);
        }

        if (root.TryGetProperty("Response", out var response))
        {
            return ResolveProductElement(response);
        }

        if (root.TryGetProperty("List", out var list))
        {
            return ResolveProductElement(list);
        }

        if (root.TryGetProperty("item", out var item))
        {
            return item;
        }

        if (root.TryGetProperty("Product", out var product) || root.TryGetProperty("product", out product))
        {
            return product;
        }

        if (root.TryGetProperty("items", out var items))
        {
            return ResolveProductElement(items);
        }

        return root;
    }

    private static string ResolveEndpoint(string configured, string fallback)
    {
        return string.IsNullOrWhiteSpace(configured) ? fallback : configured.TrimStart('/');
    }

    private static string? TryGetString(JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString(),
            JsonValueKind.Number => property.GetRawText(),
            _ => null
        };
    }

    private static string Truncate(string value) => value.Length <= 500 ? value : value[..500];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
}
