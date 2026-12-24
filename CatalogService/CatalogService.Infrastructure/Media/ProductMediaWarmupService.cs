using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CacheExtension.Abstractions;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.Media;

internal sealed class ProductMediaWarmupService : IProductMediaWarmupService
{
    private const int PageSize = 20;
    private static readonly TimeSpan CursorTtl = TimeSpan.FromDays(30);

    private readonly IProductRepository _products;
    private readonly IProductMediaResolver _resolver;
    private readonly ICacheService _cache;
    private readonly MinioOptions _options;
    private readonly ILogger<ProductMediaWarmupService> _logger;

    public ProductMediaWarmupService(
        IProductRepository products,
        IProductMediaResolver resolver,
        ICacheService cache,
        MinioOptions options,
        ILogger<ProductMediaWarmupService> logger)
    {
        _options = options;
        _products = products;
        _resolver = resolver;
        _cache = cache;
        _logger = logger;
    }

    public async Task WarmupNextBatchAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled) return;

        var cursor = await _cache.GetAsync<int?>(ProductMediaCacheKeys.WarmupCursorProducts, cancellationToken).ConfigureAwait(false);
        var pageNumber = cursor.GetValueOrDefault(1);
        if (pageNumber < 1) pageNumber = 1;

        var filter = new ProductFilter(Title: null, Category: null, Code: null, MinPrice: null, MaxPrice: null, IncludeInactive: false, StockId: null, ApplyCurrentFiscalYear: false);
        var sort = new ProductSort(ProductSortField.Stock, SortDirection.Desc);

        var page = await _products.GetPagedAsync(filter, sort, pageNumber, PageSize, cancellationToken).ConfigureAwait(false);
        if (page.Items.Count == 0)
        {
            _logger.LogInformation("Product images warmup reached end; resetting cursor to page 1");
            await _cache.SetAsync(ProductMediaCacheKeys.WarmupCursorProducts, 1, CursorTtl, cancellationToken).ConfigureAwait(false);
            return;
        }

        var codes = page.Items
            .Where(product => product.ItemType == ItemType.Goods)
            .Select(product => product.Code?.Trim())
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var code in codes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var cacheKey = ProductMediaCacheKeys.ProductImages(code!);
            var exists = await _cache.ExistsAsync(cacheKey, cancellationToken).ConfigureAwait(false);
            if (exists) continue;

            await _resolver.ResolveAndCacheAsync(code!, cancellationToken).ConfigureAwait(false);
        }

        await _cache.SetAsync(ProductMediaCacheKeys.WarmupCursorProducts, pageNumber + 1, CursorTtl, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Product images warmup processed page {Page} with {Count} codes", pageNumber, codes.Length);
    }
}
