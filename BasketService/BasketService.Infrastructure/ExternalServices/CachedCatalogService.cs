using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BasketService.Domain.Ports;
using CacheExtension.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BasketService.Infrastructure.ExternalServices;

internal sealed class CachedCatalogService : ICatalogService
{
    private readonly ICatalogService _inner;
    private readonly ICacheService _cache;
    private readonly CatalogCacheOptions _options;
    private readonly ILogger<CachedCatalogService> _logger;

    private sealed record CachedProductResult(bool Found, ProductInfo? Value);

    public CachedCatalogService(
        ICatalogService inner,
        ICacheService cache,
        IOptions<CatalogCacheOptions> options,
        ILogger<CachedCatalogService> logger)
    {
        _inner = inner;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ResolvedPrice>> ResolvePricesAsync(
        IReadOnlyCollection<PriceRequest> items,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled || items.Count == 0)
        {
            return await _inner.ResolvePricesAsync(items, cancellationToken).ConfigureAwait(false);
        }

        var cached = new Dictionary<string, ResolvedPrice>(StringComparer.Ordinal);
        var missing = new List<PriceRequest>(items.Count);

        foreach (var item in items)
        {
            var key = PriceKey(item);
            var value = await _cache.GetAsync<ResolvedPrice>(key, cancellationToken).ConfigureAwait(false);
            if (value is not null)
                cached[key] = value;
            else
                missing.Add(item);
        }

        Dictionary<string, ResolvedPrice> resolvedMap = new(StringComparer.Ordinal);
        if (missing.Count > 0)
        {
            var resolved = await _inner.ResolvePricesAsync(missing, cancellationToken).ConfigureAwait(false);
            foreach (var r in resolved)
            {
                var key = PriceKey(new PriceRequest(r.SaleTypeId, r.ItemId, r.UnitId));
                resolvedMap[key] = r;
            }

            var ttl = TimeSpan.FromSeconds(Math.Max(1, _options.PriceTtlSeconds));
            var negativeTtl = TimeSpan.FromSeconds(Math.Max(1, _options.NegativeTtlSeconds));

            foreach (var req in missing)
            {
                var key = PriceKey(req);
                if (!resolvedMap.TryGetValue(key, out var r))
                {
                    // Defensive: catalog should return one entry per request, but cache a negative if it doesn't.
                    r = new ResolvedPrice(req.SaleTypeId, req.ItemId, req.UnitId, null, null, false);
                }

                var entryTtl = r.Found && r.Fee.HasValue ? ttl : negativeTtl;
                try
                {
                    await _cache.SetAsync(key, r, entryTtl, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to cache price for {Key}", key);
                }
            }
        }

        var result = new List<ResolvedPrice>(items.Count);
        foreach (var item in items)
        {
            var key = PriceKey(item);
            if (cached.TryGetValue(key, out var c))
                result.Add(c);
            else if (resolvedMap.TryGetValue(key, out var r))
                result.Add(r);
            else
                result.Add(new ResolvedPrice(item.SaleTypeId, item.ItemId, item.UnitId, null, null, false));
        }

        return result;
    }

    public async Task<IReadOnlyCollection<StockAvailability>> CheckAvailabilityAsync(
        IReadOnlyCollection<StockRequest> items,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled || items.Count == 0)
        {
            return await _inner.CheckAvailabilityAsync(items, cancellationToken).ConfigureAwait(false);
        }

        // Stock is volatile; cache is best-effort with a very short TTL.
        var cached = new Dictionary<string, StockAvailability>(StringComparer.Ordinal);
        var missing = new List<StockRequest>(items.Count);

        foreach (var item in items)
        {
            var key = AvailabilityKey(item);
            var value = await _cache.GetAsync<StockAvailability>(key, cancellationToken).ConfigureAwait(false);
            if (value is not null)
                cached[key] = value;
            else
                missing.Add(item);
        }

        Dictionary<string, StockAvailability> resolvedMap = new(StringComparer.Ordinal);
        if (missing.Count > 0)
        {
            var resolved = await _inner.CheckAvailabilityAsync(missing, cancellationToken).ConfigureAwait(false);
            foreach (var r in resolved)
            {
                var key = AvailabilityKey(new StockRequest(r.ItemId, r.UnitId, r.Quantity));
                resolvedMap[key] = r;
            }

            var ttl = TimeSpan.FromSeconds(Math.Max(1, _options.AvailabilityTtlSeconds));
            foreach (var req in missing)
            {
                var key = AvailabilityKey(req);
                if (!resolvedMap.TryGetValue(key, out var r))
                {
                    r = new StockAvailability(req.ItemId, req.UnitId, req.Quantity, false, null);
                }

                try
                {
                    await _cache.SetAsync(key, r, ttl, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to cache availability for {Key}", key);
                }
            }
        }

        var result = new List<StockAvailability>(items.Count);
        foreach (var item in items)
        {
            var key = AvailabilityKey(item);
            if (cached.TryGetValue(key, out var c))
                result.Add(c);
            else if (resolvedMap.TryGetValue(key, out var r))
                result.Add(r);
            else
                result.Add(new StockAvailability(item.ItemId, item.UnitId, item.Quantity, false, null));
        }

        return result;
    }

    public async Task<ProductInfo?> GetProductAsync(string productId, CancellationToken cancellationToken)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(productId))
        {
            return await _inner.GetProductAsync(productId, cancellationToken).ConfigureAwait(false);
        }

        var key = ProductKey(productId);
        var cached = await _cache.GetAsync<CachedProductResult>(key, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            return cached.Found ? cached.Value : null;
        }

        var value = await _inner.GetProductAsync(productId, cancellationToken).ConfigureAwait(false);
        var ttl = TimeSpan.FromSeconds(Math.Max(1, value is null ? _options.NegativeTtlSeconds : _options.ProductTtlSeconds));

        try
        {
            await _cache.SetAsync(key, new CachedProductResult(value is not null, value), ttl, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to cache product for {Key}", key);
        }

        return value;
    }

    public Task<CheckoutValidationResult> ValidateCheckoutAsync(
        IReadOnlyCollection<CheckoutItemRequest> items,
        CancellationToken cancellationToken)
        => _inner.ValidateCheckoutAsync(items, cancellationToken);

    private string ProductKey(string productId)
        => $"{_options.KeyPrefix}product:{productId.Trim()}";

    private string PriceKey(PriceRequest req)
        => $"{_options.KeyPrefix}price:v2:{req.SaleTypeId}:{req.ItemId}:{(string.IsNullOrWhiteSpace(req.UnitId) ? "-" : req.UnitId)}";

    private string AvailabilityKey(StockRequest req)
        => $"{_options.KeyPrefix}stock:{req.ItemId}:{(string.IsNullOrWhiteSpace(req.UnitId) ? "-" : req.UnitId)}:{req.Quantity}";
}
