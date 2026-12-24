using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Sepidar.Models;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.Sepidar;

internal sealed class SepidarProductSource(
    IHttpRestClientFactory restClientFactory,
    IOptions<CatalogSyncOptions> options,
    ILogger<SepidarProductSource> logger) : ISepidarProductSource
{
    private readonly IHttpRestClient _catalogClient = restClientFactory.Get("CatalogService");
    private readonly CatalogSyncOptions _options = options.Value;
    private readonly ILogger<SepidarProductSource> _logger = logger;

    public async Task<IReadOnlyList<DidarProductSyncInput>> FetchAllProductsForSnapshotAsync(
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 500);
        var pageNumber = 1;
        var products = new List<DidarProductSyncInput>();

        while (true)
        {
            var (batch, totalCount) = await FetchProductBatchAsync(pageNumber, pageSize, cancellationToken);
            if (batch.Count == 0)
            {
                break;
            }

            products.AddRange(batch);
            _logger.LogInformation(
                "Fetched CatalogService product snapshot page {PageNumber}: {BatchCount} products, Accumulated={Accumulated}, TotalCount={TotalCount}.",
                pageNumber,
                batch.Count,
                products.Count,
                totalCount);

            if (batch.Count < pageSize || (totalCount > 0 && products.Count >= totalCount))
            {
                break;
            }

            pageNumber++;
        }

        return products;
    }

    public async Task<(IReadOnlyList<DidarProductSyncInput> Products, int TotalCount)> FetchProductBatchAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 500);

        try
        {
            var query = BuildProductPageQuery(pageNumber, pageSize);
            var json = await _catalogClient.GetAsync(ProductEndpoint, query: query, ct: cancellationToken);
            return ParseProductList(json);
        }
        catch (HttpRequestFailedException httpEx)
        {
            _logger.LogError(
                "CatalogService returned {StatusCode} while fetching page {PageNumber}: {Body}",
                httpEx.StatusCode,
                pageNumber,
                Truncate(httpEx.ResponseBody));
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching product batch from CatalogService page {PageNumber}: {Message}", pageNumber, ex.Message);
            throw;
        }
    }

    public async Task<DidarProductSyncInput?> FetchProductByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var normalizedCode = code.Trim();
        var routeCode = Uri.EscapeDataString(normalizedCode);
        try
        {
            var template = string.IsNullOrWhiteSpace(_options.ProductByCodeEndpointTemplate)
                ? "v1/api/Product/ByCode/{code}"
                : _options.ProductByCodeEndpointTemplate.TrimStart('/');
            if (!template.Contains("{code}", StringComparison.OrdinalIgnoreCase))
            {
                var products = await FetchAllProductsForSnapshotAsync(500, cancellationToken).ConfigureAwait(false);
                return products.FirstOrDefault(product =>
                    string.Equals(product.Code, normalizedCode, StringComparison.OrdinalIgnoreCase));
            }

            var path = template.Replace("{code}", routeCode, StringComparison.OrdinalIgnoreCase);
            var query = BuildStockQuery();
            var json = await _catalogClient.GetAsync(path, query: query, ct: cancellationToken);
            var product = JsonSerializer.Deserialize<SepidarProductDto>(json, JsonOptions);
            return product?.ToDidarProductSyncInput(json);
        }
        catch (HttpRequestFailedException httpEx) when (httpEx.StatusCodeValue == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch CatalogService product by code {Code}: {Message}", code, ex.Message);
            throw;
        }
    }

    private string ProductEndpoint => string.IsNullOrWhiteSpace(_options.ProductEndpoint)
        ? "v1/api/Product"
        : _options.ProductEndpoint.TrimStart('/');

    private Dictionary<string, string?> BuildProductPageQuery(int pageNumber, int pageSize)
    {
        var query = new Dictionary<string, string?>
        {
            ["sort"] = "code",
            ["order"] = "1",
            ["includeInactive"] = "true",
            ["pageSize"] = pageSize.ToString(),
            ["pageNumber"] = pageNumber.ToString()
        };

        AddStockQuery(query);
        return query;
    }

    private Dictionary<string, string?> BuildStockQuery()
    {
        var query = new Dictionary<string, string?>();
        AddStockQuery(query);
        return query;
    }

    private void AddStockQuery(IDictionary<string, string?> query)
    {
        query["stockId"] = string.IsNullOrWhiteSpace(_options.DefaultStockId)
            ? null
            : _options.DefaultStockId.Trim();
        query["applyCurrentFiscalYear"] = "true";
    }

    private static (IReadOnlyList<DidarProductSyncInput> Products, int TotalCount) ParseProductList(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var totalCount = 0;
        JsonElement items;

        if (root.ValueKind == JsonValueKind.Array)
        {
            var products = MapProducts(root);
            return (products, products.Count);
        }

        if (root.TryGetProperty("totalCount", out var totalCountElement) ||
            root.TryGetProperty("TotalCount", out totalCountElement))
        {
            totalCount = totalCountElement.GetInt32();
        }

        if (root.TryGetProperty("items", out items) || root.TryGetProperty("Items", out items))
        {
            return (MapProducts(items), totalCount);
        }

        return (Array.Empty<DidarProductSyncInput>(), totalCount);
    }

    private static IReadOnlyList<DidarProductSyncInput> MapProducts(JsonElement items)
    {
        var products = new List<DidarProductSyncInput>();
        foreach (var item in items.EnumerateArray())
        {
            var raw = item.GetRawText();
            var product = JsonSerializer.Deserialize<SepidarProductDto>(raw, JsonOptions);
            if (product is not null)
            {
                products.Add(product.ToDidarProductSyncInput(raw));
            }
        }

        return products;
    }

    private static string Truncate(string value)
    {
        return value.Length <= 500 ? value : value[..500];
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
}
