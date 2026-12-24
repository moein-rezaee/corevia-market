using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using CacheExtension.Abstractions;
using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.SepidarRest.Search;
using CatalogService.Infrastructure.Sepidar;
using CatalogService.Infrastructure.Sepidar.Mappers;
using CatalogService.Infrastructure.Sepidar.Models;
using ErrorHandling.Core.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatalogService.Infrastructure.Cache;

public sealed class CatalogDataCache
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ICacheService _cacheService;
    private readonly ICacheSnapshotService _snapshotCache;
    private readonly SepidarClient _client;
    private readonly ILogger<CatalogDataCache> _logger;
    private readonly TimeSpan _unitTtl;
    private readonly TimeSpan _currencyTtl;
    private readonly TimeSpan _stockTtl;
    private readonly TimeSpan _stockSnapshotTtl;
    private readonly TimeSpan _saleTypeTtl;
    private readonly TimeSpan _itemTtl;
    private readonly TimeSpan _itemSnapshotTtl;
    private readonly TimeSpan _priceTtl;
    private readonly TimeSpan _priceSnapshotTtl;
    private readonly TimeSpan _productTtl;
    private readonly TimeSpan _productSnapshotTtl;
    private readonly decimal _priceMinimumFee;

    public CatalogDataCache(
        ICacheService cacheService,
        ICacheSnapshotService snapshotCache,
        SepidarClient client,
        IOptions<SepidarOptions> options,
        ILogger<CatalogDataCache> logger)
    {
        _cacheService = cacheService;
        _snapshotCache = snapshotCache;
        _client = client;
        _logger = logger;

        var cacheTtlOptions = options.Value.CacheTtl ?? new SepidarCacheTtlOptions();
        _unitTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.UnitsMinutes, 1));
        _currencyTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.CurrenciesMinutes, 1));
        _stockTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.StocksMinutes, 1));
        _stockSnapshotTtl = TimeSpan.FromMinutes(Math.Max(
            Math.Max(cacheTtlOptions.ProductsSnapshotMinutes, cacheTtlOptions.StocksMinutes),
            1));
        _saleTypeTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.SaleTypesMinutes, 1));
        _itemTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.ItemsMinutes, 1));
        _itemSnapshotTtl = TimeSpan.FromMinutes(Math.Max(
            Math.Max(cacheTtlOptions.ItemsSnapshotMinutes, cacheTtlOptions.ItemsMinutes),
            1));
        _priceTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.PricesMinutes, 1));
        _priceSnapshotTtl = TimeSpan.FromMinutes(Math.Max(
            Math.Max(cacheTtlOptions.ProductsSnapshotMinutes, cacheTtlOptions.PricesMinutes),
            1));
        _productTtl = TimeSpan.FromMinutes(Math.Max(cacheTtlOptions.ProductsMinutes, 1));
        _productSnapshotTtl = TimeSpan.FromMinutes(Math.Max(
            Math.Max(cacheTtlOptions.ProductsSnapshotMinutes, cacheTtlOptions.ProductsMinutes),
            1));

        var priceFilterOptions = options.Value.PriceFilters ?? new SepidarPriceFilterOptions();
        _priceMinimumFee = Math.Max(priceFilterOptions.MinimumFee, decimal.Zero);
    }

    public async Task<IReadOnlyCollection<Unit>> GetUnitsAsync(CancellationToken cancellationToken)
    {
        var cached = await _cacheService.GetAsync<Unit[]>(CacheKeys.Units, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            _logger.LogDebug("Returning {Count} catalog units from cache", cached.Length);
            return cached;
        }

        var units = await FetchUnitsAsync(cancellationToken).ConfigureAwait(false);
        await _cacheService.SetAsync(CacheKeys.Units, units, _unitTtl, cancellationToken).ConfigureAwait(false);
        return units;
    }

    public async Task RefreshUnitsAsync(CancellationToken cancellationToken)
    {
        var units = await FetchUnitsAsync(cancellationToken).ConfigureAwait(false);
        await _cacheService.SetAsync(CacheKeys.Units, units, _unitTtl, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Catalog units cache refreshed with {Count} entries", units.Length);
    }



    public async Task<IReadOnlyCollection<Currency>> GetCurrenciesAsync(CancellationToken cancellationToken)
    {
        var cached = await _cacheService.GetAsync<Currency[]>(CacheKeys.Currencies, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            _logger.LogDebug("Returning {Count} catalog currencies from cache", cached.Length);
            return cached;
        }

        var currencies = await FetchCurrenciesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheService.SetAsync(CacheKeys.Currencies, currencies, _currencyTtl, cancellationToken).ConfigureAwait(false);
        return currencies;
    }

    public async Task RefreshCurrenciesAsync(CancellationToken cancellationToken)
    {
        var currencies = await FetchCurrenciesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheService.SetAsync(CacheKeys.Currencies, currencies, _currencyTtl, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Catalog currencies cache refreshed with {Count} entries", currencies.Length);
    }

    public async Task<IReadOnlyCollection<Stock>> GetStocksAsync(CancellationToken cancellationToken)
    {
        return await _snapshotCache.GetOrFetchAsync(BuildStockSnapshotRequest(), cancellationToken).ConfigureAwait(false);
    }

    public async Task RefreshStocksAsync(CancellationToken cancellationToken)
    {
        try
        {
            var stocks = await _snapshotCache.RefreshAsync(BuildStockSnapshotRequest(), cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Catalog stocks cache refreshed with {Count} entries", stocks.Length);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping stocks cache refresh; keeping last healthy snapshot");
        }
    }

    public async Task<IReadOnlyCollection<SaleType>> GetSaleTypesAsync(CancellationToken cancellationToken)
    {
        var cached = await _cacheService.GetAsync<SaleType[]>(CacheKeys.SaleTypes, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            _logger.LogDebug("Returning {Count} catalog sale types from cache", cached.Length);
            return cached;
        }

        var saleTypes = await FetchSaleTypesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheService.SetAsync(CacheKeys.SaleTypes, saleTypes, _saleTypeTtl, cancellationToken).ConfigureAwait(false);
        return saleTypes;
    }

    public async Task RefreshSaleTypesAsync(CancellationToken cancellationToken)
    {
        var saleTypes = await FetchSaleTypesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheService.SetAsync(CacheKeys.SaleTypes, saleTypes, _saleTypeTtl, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Catalog sale types cache refreshed with {Count} entries", saleTypes.Length);
    }

    public async Task<IReadOnlyCollection<Item>> GetItemsAsync(CancellationToken cancellationToken)
    {
        return await _snapshotCache.GetOrFetchAsync(BuildItemSnapshotRequest(), cancellationToken).ConfigureAwait(false);
    }

    public Task<Item[]> GetLiveItemsAsync(CancellationToken cancellationToken) => FetchItemsAsync(cancellationToken);
    public Task<Price[]> GetLivePricesAsync(CancellationToken cancellationToken) => FetchPricesAsync(cancellationToken);
    public Task<Stock[]> GetLiveStocksAsync(CancellationToken cancellationToken) => FetchStocksAsync(cancellationToken);

    public async Task RefreshItemsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var items = await _snapshotCache.RefreshAsync(BuildItemSnapshotRequest(), cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Catalog items cache refreshed with {Count} entries", items.Length);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping items cache refresh; keeping last healthy snapshot");
        }
    }

    public async Task<IReadOnlyCollection<Price>> GetPricesAsync(CancellationToken cancellationToken)
    {
        return await _snapshotCache.GetOrFetchAsync(BuildPriceSnapshotRequest(), cancellationToken).ConfigureAwait(false);
    }

    public async Task RefreshPricesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var prices = await _snapshotCache.RefreshAsync(BuildPriceSnapshotRequest(), cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Catalog prices cache refreshed with {Count} entries", prices.Length);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping prices cache refresh; keeping last healthy snapshot");
        }
    }

    public async Task<IReadOnlyCollection<Product>> GetProductsAsync(CancellationToken cancellationToken)
    {
        return await _snapshotCache.GetOrFetchAsync(BuildProductSnapshotRequest(), cancellationToken).ConfigureAwait(false);
    }

    public async Task RefreshProductsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var products = await _snapshotCache.RefreshAsync(BuildProductSnapshotRequest(), cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Catalog products cache refreshed with {Count} entries", products.Length);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping products cache refresh; keeping last healthy snapshot");
        }
    }

    private async Task<Unit[]> FetchUnitsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching units from Sepidar");
        string response;
        try
        {
            response = await _client.GetAsync("/v1/api/Units", cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Failed to fetch units from Sepidar.", innerException: ex);
        }

        try
        {
            var units = JsonSerializer.Deserialize<IReadOnlyCollection<SepidarUnitResponse>>(response, SerializerOptions)
                        ?? [];
            return [.. units.Select(UnitMapper.ToDomain)];
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize units payload from Sepidar.");
            throw new ExternalServiceException("Invalid units payload received from Sepidar.", innerException: ex);
        }
    }



    private async Task<Currency[]> FetchCurrenciesAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching currencies from Sepidar");
        string response;
        try
        {
            response = await _client.GetAsync("/v1/api/Currencies", cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Failed to fetch currencies from Sepidar.", innerException: ex);
        }

        try
        {
            var currencies = JsonSerializer.Deserialize<IReadOnlyCollection<SepidarCurrencyResponse>>(response, SerializerOptions)
                            ?? [];
            return [.. currencies.Select(CurrencyMapper.ToDomain)];
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize currencies payload from Sepidar.");
            throw new ExternalServiceException("Invalid currencies payload received from Sepidar.", innerException: ex);
        }
    }

    private async Task<Stock[]> FetchStocksAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching stocks from Sepidar");
        string response;
        try
        {
            response = await _client.GetAsync("/v1/api/Stocks", cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Failed to fetch stocks from Sepidar.", innerException: ex);
        }

        try
        {
            var stocks = JsonSerializer.Deserialize<IReadOnlyCollection<SepidarStockResponse>>(response, SerializerOptions)
                         ?? [];
            return [.. stocks.Select(StockMapper.ToDomain)];
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize stocks payload from Sepidar.");
            throw new ExternalServiceException("Invalid stocks payload received from Sepidar.", innerException: ex);
        }
    }

    private async Task<SaleType[]> FetchSaleTypesAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching sale types from Sepidar");
        string response;
        try
        {
            response = await _client.GetAsync("/v1/api/SaleTypes", cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Failed to fetch sale types from Sepidar.", innerException: ex);
        }

        try
        {
            var saleTypes = JsonSerializer.Deserialize<IReadOnlyCollection<SepidarSaleTypeResponse>>(response, SerializerOptions)
                            ?? [];
            return [.. saleTypes.Select(SaleTypeMapper.ToDomain)];
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize sale types payload from Sepidar.");
            throw new ExternalServiceException("Invalid sale types payload received from Sepidar.", innerException: ex);
        }
    }

    private async Task<Item[]> FetchItemsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching items from Sepidar");
        string response;
        try
        {
            response = await _client.GetAsync("/v1/api/Items", cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Failed to fetch items from Sepidar.", innerException: ex);
        }

        try
        {
            var items = JsonSerializer.Deserialize<IReadOnlyCollection<SepidarItemResponse>>(response, SerializerOptions)
                        ?? [];
            return [.. items.Select(ItemMapper.ToDomain)];
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize items payload from Sepidar.");
            throw new ExternalServiceException("Invalid items payload received from Sepidar.", innerException: ex);
        }
    }

    private async Task<Price[]> FetchPricesAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching prices from Sepidar");
        string response;
        try
        {
            response = await _client.GetAsync("/v1/api/PriceNoteItems", cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Failed to fetch prices from Sepidar.", innerException: ex);
        }

        try
        {
            var prices = JsonSerializer.Deserialize<IReadOnlyCollection<SepidarPriceResponse>>(response, SerializerOptions)
                         ?? Array.Empty<SepidarPriceResponse>();

            IEnumerable<Price> domainPrices = prices.Select(PriceMapper.ToDomain);
            if (_priceMinimumFee > decimal.Zero)
            {
                domainPrices = domainPrices.Where(price => price.Fee >= _priceMinimumFee);
            }

            return [.. domainPrices];
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize prices payload from Sepidar.");
            throw new ExternalServiceException("Invalid prices payload received from Sepidar.", innerException: ex);
        }
    }

    private async Task<Product[]> FetchProductsAsync(CancellationToken cancellationToken)
    {
        // These sources are independent. Fetch them together so a cold product
        // snapshot does not wait for each Sepidar endpoint one after another.
        var itemsTask = GetItemsAsync(cancellationToken);
        var pricesTask = GetPricesAsync(cancellationToken);
        var saleTypesTask = GetSaleTypesAsync(cancellationToken);
        var currenciesTask = GetCurrenciesAsync(cancellationToken);
        var unitsTask = GetUnitsAsync(cancellationToken);

        await Task.WhenAll(itemsTask, pricesTask, saleTypesTask, currenciesTask, unitsTask)
            .ConfigureAwait(false);

        var items = await itemsTask.ConfigureAwait(false);
        var prices = await pricesTask.ConfigureAwait(false);
        var saleTypes = await saleTypesTask.ConfigureAwait(false);
        var currencies = await currenciesTask.ConfigureAwait(false);
        var units = await unitsTask.ConfigureAwait(false);

        var unitLookup = units.ToDictionary(x => x.Id, x => x, StringComparer.OrdinalIgnoreCase);
        var currencyLookup = currencies.ToDictionary(x => x.Id, x => x, StringComparer.OrdinalIgnoreCase);
        var saleTypeLookup = saleTypes.ToDictionary(x => x.Id, x => x, StringComparer.OrdinalIgnoreCase);

        var pricesByItem = prices
            .GroupBy(x => x.ItemId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.OrdinalIgnoreCase);

        var products = new List<Product>(items.Count);

        foreach (var item in items)
        {
            var normalizedTitle = TextNormalizer.Normalize(item.Title);
            var normalizedTitleCompact = TextNormalizer.NormalizeCompact(item.Title);
            var titleTokens = TextNormalizer.Tokenize(item.Title);
            var normalizedCode = TextNormalizer.NormalizeCompact(item.Code);

            var productPrices = pricesByItem.TryGetValue(item.Id, out var priceList)
                ? priceList.Select(price =>
                {
                    var currencyTitle = currencyLookup.TryGetValue(price.CurrencyId, out var currency)
                        ? currency.Title
                        : string.Empty;
                    var saleTypeTitle = saleTypeLookup.TryGetValue(price.SaleTypeId, out var saleType)
                        ? saleType.Title
                        : string.Empty;

                    return new ProductPrice
                    {
                        Value = price.Fee,
                        Currency = currencyTitle,
                        SaleType = saleTypeTitle,
                        SaleTypeId = Guid.TryParse(price.SaleTypeId, out var saleTypeGuid) ? saleTypeGuid : null,
                        UnitId = Guid.TryParse(price.UnitId, out var unitGuid) ? unitGuid : null
                    };
                }).ToArray()
                : [];

            var displayPrice = productPrices.Length > 0 ? productPrices.Max(x => x.Value) : (decimal?)null;
            var maxPrice = productPrices.Length > 0 ? productPrices.Max(x => x.Value) : (decimal?)null;

            var unitTitle = !string.IsNullOrWhiteSpace(item.PrimaryUnitId)
                            && unitLookup.TryGetValue(item.PrimaryUnitId, out var unit)
                ? unit.Title
                : string.Empty;

            products.Add(new Product
            {
                Id = item.Id,
                Code = item.Code,
                Title = item.Title,
                IsActive = item.IsActive,
                IsSellable = item.IsSellable,
                ItemType = item.Type,
                NormalizedTitle = normalizedTitle,
                NormalizedTitleCompact = normalizedTitleCompact,
                NormalizedTitleTokens = titleTokens,
                NormalizedCode = normalizedCode,
                UnitTitle = unitTitle,
                Stock = item.TotalInventory,
                Weight = item.Weight,
                Volume = item.Volume,
                ConsumerFee = item.ConsumerFee,
                MinPrice = displayPrice,
                MaxPrice = maxPrice,
                IsTaxExempt = item.IsTaxExempt,
                TaxRate = item.TaxRate,
                DutyRate = item.DutyRate,
                BrokerSellable = item.BrokerSellable,
                Prices = productPrices,
                Media = []
            });
        }

        return [.. products];
    }

    private SnapshotCacheRequest<Item[]> BuildItemSnapshotRequest()
        => new()
        {
            PrimaryKey = CacheKeys.Items,
            SnapshotKey = CacheKeys.ItemsSnapshot,
            PrimaryTtl = _itemTtl,
            SnapshotTtl = _itemSnapshotTtl,
            ResourceName = "catalog items",
            Fetch = FetchItemsAsync
        };

    private SnapshotCacheRequest<Price[]> BuildPriceSnapshotRequest()
        => new()
        {
            PrimaryKey = CacheKeys.Prices,
            SnapshotKey = CacheKeys.PricesSnapshot,
            PrimaryTtl = _priceTtl,
            SnapshotTtl = _priceSnapshotTtl,
            ResourceName = "catalog prices",
            Fetch = FetchPricesAsync
        };

    private SnapshotCacheRequest<Stock[]> BuildStockSnapshotRequest()
        => new()
        {
            PrimaryKey = CacheKeys.Stocks,
            SnapshotKey = CacheKeys.StocksSnapshot,
            PrimaryTtl = _stockTtl,
            SnapshotTtl = _stockSnapshotTtl,
            ResourceName = "catalog stocks",
            Fetch = FetchStocksAsync
        };

    private SnapshotCacheRequest<Product[]> BuildProductSnapshotRequest()
        => new()
        {
            PrimaryKey = CacheKeys.Products,
            SnapshotKey = CacheKeys.ProductsSnapshot,
            PrimaryTtl = _productTtl,
            SnapshotTtl = _productSnapshotTtl,
            ResourceName = "catalog products",
            Fetch = FetchProductsAsync
        };
}
