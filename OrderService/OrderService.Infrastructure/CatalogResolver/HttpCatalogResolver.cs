using System.Text.Json;
using HttpClientRestExtension.Abstractions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Ports;

namespace OrderService.Infrastructure.CatalogResolver;

internal sealed class HttpCatalogResolver(IHttpRestClient restClient, ILogger<HttpCatalogResolver> logger) : ICatalogResolver
{
    private readonly IHttpRestClient _restClient = restClient;
    private readonly ILogger<HttpCatalogResolver> _logger = logger;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private CatalogDefaults? _cachedDefaults;
    private DateTime _cacheExpiry = DateTime.MinValue;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    public async Task<CatalogDefaults> GetDefaultsAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedDefaults is not null && DateTime.UtcNow < _cacheExpiry)
        {
            return _cachedDefaults;
        }

        try
        {
            var json = await _restClient.GetAsync("v1/api/Defaults", ct: cancellationToken).ConfigureAwait(false);
            var dto = JsonSerializer.Deserialize<DefaultsDto>(json, JsonOptions);
            var defaults = dto is null ? new CatalogDefaults() : new CatalogDefaults
            {
                CurrencyId = dto.DefaultCurrencyId,
                SaleTypeId = dto.DefaultSaleTypeId,
                StockId = dto.DefaultStockId,
                WalletTopUpItemId = dto.DefaultWalletTopUpItemId
            };
            if (defaults.IsValid)
            {
                _cachedDefaults = defaults;
                _cacheExpiry = DateTime.UtcNow.Add(CacheDuration);
            }
            return defaults;
        }
        catch (Exception ex) when (ex is HttpRequestFailedException or HttpRequestException or JsonException)
        {
            _logger.LogWarning(ex, "CatalogService defaults lookup failed");
            return new CatalogDefaults();
        }
    }

    public async Task<IReadOnlyCollection<ItemValidationResult>> ValidateItemsAsync(
        IReadOnlyCollection<string> itemIds,
        CancellationToken cancellationToken = default)
    {
        if (itemIds.Count == 0) return [];

        try
        {
            var json = await _restClient
                .PostAsync("v1/api/Item/ValidateBatch", itemIds.ToArray(), ct: cancellationToken)
                .ConfigureAwait(false);

            var results = JsonSerializer.Deserialize<ItemValidationDto[]>(json, JsonOptions) ?? [];

            return [.. results.Select(x => new ItemValidationResult
            {
                ItemId = x.ItemId,
                Exists = x.Exists,
                Title = x.Title
            })];
        }
        catch (HttpRequestFailedException ex)
        {
            _logger.LogWarning("CatalogService validate returned {StatusCode}", ex.StatusCode);
            return [.. itemIds.Select(id => new ItemValidationResult { ItemId = id, Exists = false })];
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CatalogService validation call failed");
            return [.. itemIds.Select(id => new ItemValidationResult { ItemId = id, Exists = false })];
        }
    }

    public async Task<ProductResolutionResult?> ResolveProductByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        try
        {
            var json = await _restClient
                .GetAsync($"v1/api/products/{Uri.EscapeDataString(code.Trim())}/verify", ct: cancellationToken)
                .ConfigureAwait(false);

            var dto = JsonSerializer.Deserialize<ProductVerifyDto>(json, JsonOptions);
            if (dto is null)
            {
                return null;
            }

            return new ProductResolutionResult
            {
                Code = dto.Sku ?? code,
                Exists = dto.Exists,
                Active = dto.Active,
                ProductId = dto.ProductId,
                Title = dto.Title
            };
        }
        catch (HttpRequestFailedException ex)
        {
            _logger.LogWarning("CatalogService product verify returned {StatusCode} for code {Code}", ex.StatusCode, code);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CatalogService product verify call failed for code {Code}", code);
            return null;
        }
    }

    private sealed class ItemValidationDto
    {
        public string ItemId { get; set; } = string.Empty;
        public bool Exists { get; set; }
        public string? Title { get; set; }
    }

    private sealed class ProductVerifyDto
    {
        public string? Sku { get; set; }
        public bool Exists { get; set; }
        public bool Active { get; set; }
        public decimal Stock { get; set; }
        public string? ProductId { get; set; }
        public string? Title { get; set; }
    }

    private sealed class DefaultsDto
    {
        public string? DefaultCurrencyId { get; set; }
        public string? DefaultStockId { get; set; }
        public string? DefaultSaleTypeId { get; set; }
        public string? DefaultWalletTopUpItemId { get; set; }
    }
}
