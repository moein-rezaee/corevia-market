using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using CatalogService.Infrastructure.SepidarRest.Search;
using CatalogService.Application.Common.Configuration;
using Microsoft.Extensions.Options;

namespace CatalogService.Infrastructure.Products;

internal sealed class CachedProductRepository : IProductRepository
{
    private readonly CatalogDataCache _cache;
    private readonly IOptions<ProductVisibilityOptions> _visibilityOptions;

    public CachedProductRepository(
        CatalogDataCache cache,
        IOptions<ProductVisibilityOptions> visibilityOptions)
    {
        _cache = cache;
        _visibilityOptions = visibilityOptions;
    }

    public async Task<PagedResult<Product>> GetPagedAsync(
        ProductFilter filter,
        ProductSort sort,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var products = await _cache.GetProductsAsync(cancellationToken).ConfigureAwait(false);

        IEnumerable<Product> query = products
            .Where(product =>
                product.ItemType == ItemType.Goods &&
                product.IsSellable &&
                (filter.IncludeInactive || product.IsActive));

        query = ApplyFilters(query, filter);
        var availabilityThreshold = Math.Max(0m, _visibilityOptions.Value.MinimumStock);
        query = ApplySorting(query, sort, availabilityThreshold);

        var total = query.Count();
        var paged = query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<Product>(paged, pageNumber, pageSize, total);
    }

    public async Task<Product?> GetByIdAsync(string id, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
    {
        var products = await _cache.GetProductsAsync(cancellationToken).ConfigureAwait(false);
        var product = products.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));

        return IsVisibleProduct(product) ? product : null;
    }

    public async Task<Product?> GetByCodeAsync(string code, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
    {
        var normalizedCode = TextNormalizer.NormalizeCompact(code);
        if (string.IsNullOrWhiteSpace(normalizedCode))
        {
            return null;
        }

        var products = await _cache.GetProductsAsync(cancellationToken).ConfigureAwait(false);
        var product = products.FirstOrDefault(x =>
            !string.IsNullOrWhiteSpace(x.NormalizedCode) &&
            string.Equals(x.NormalizedCode, normalizedCode, StringComparison.Ordinal));

        return IsVisibleProduct(product) ? product : null;
    }

    public async Task<IReadOnlyCollection<Product>> GetAllAsync(CancellationToken cancellationToken)
    {
        var products = await _cache.GetProductsAsync(cancellationToken).ConfigureAwait(false);
        return [.. products.Where(IsVisibleProduct)];
    }

    private static IEnumerable<Product> ApplyFilters(IEnumerable<Product> source, ProductFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            var normalized = TextNormalizer.Normalize(filter.Category);
            var compact = TextNormalizer.NormalizeCompact(filter.Category);
            var tokens = TextNormalizer.Tokenize(filter.Category);

            source = source.Where(product => MatchesTitle(product, normalized, compact, tokens, requireAllTokens: false));
        }

        if (!string.IsNullOrWhiteSpace(filter.Title))
        {
            var normalized = TextNormalizer.Normalize(filter.Title);
            var compact = TextNormalizer.NormalizeCompact(filter.Title);
            var tokens = TextNormalizer.Tokenize(filter.Title);

            source = source.Where(product => MatchesTitle(product, normalized, compact, tokens, requireAllTokens: true));
        }

        if (!string.IsNullOrWhiteSpace(filter.Code))
        {
            var normalizedCode = TextNormalizer.NormalizeCompact(filter.Code);
            source = source.Where(product =>
                !string.IsNullOrEmpty(product.NormalizedCode) &&
                product.NormalizedCode.Contains(normalizedCode, StringComparison.Ordinal));
        }

        if (filter.MinPrice is not null)
        {
            source = source.Where(product => product.MinPrice.HasValue && product.MinPrice.Value >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice is not null)
        {
            source = source.Where(product => product.MaxPrice.HasValue && product.MaxPrice.Value <= filter.MaxPrice.Value);
        }

        if (filter.SaleTypeIds is { Count: > 0 })
        {
            source = source.Where(product =>
                product.Prices.Any(price => price.SaleTypeId.HasValue && filter.SaleTypeIds.Contains(price.SaleTypeId.Value)));
        }

        return source;
    }

    private static IEnumerable<Product> ApplySorting(
        IEnumerable<Product> source,
        ProductSort sort,
        decimal availabilityThreshold)
    {
        // For "newest-first" behavior (Code DESC), apply stock as secondary priority.
        // This keeps the result aligned with UI expectation: latest products first,
        // then higher stock for identical/new-close codes.
        if (sort.Field == ProductSortField.Code && sort.Direction == SortDirection.Desc)
        {
            return source
                .OrderBy(product => product.Stock < availabilityThreshold)
                .ThenByDescending(product => product.Code, StringComparer.OrdinalIgnoreCase)
                .ThenByDescending(product => product.Stock)
                .ThenByDescending(product => product.Id, StringComparer.OrdinalIgnoreCase);
        }

        return sort.Field switch
        {
            ProductSortField.Title => OrderByString(source, product => product.Title, sort.Direction, availabilityThreshold),
            ProductSortField.Code => OrderByString(source, product => product.Code, sort.Direction, availabilityThreshold),
            ProductSortField.PriceValue => OrderByNullableDecimal(source, product => product.MinPrice, sort.Direction, availabilityThreshold),
            ProductSortField.Weight => OrderByNullableDecimal(source, product => product.Weight, sort.Direction, availabilityThreshold),
            ProductSortField.Volume => OrderByNullableDecimal(source, product => product.Volume, sort.Direction, availabilityThreshold),
            ProductSortField.TaxRate => OrderByNullableDecimal(source, product => product.TaxRate, sort.Direction, availabilityThreshold),
            ProductSortField.DutyRate => OrderByNullableDecimal(source, product => product.DutyRate, sort.Direction, availabilityThreshold),
            ProductSortField.Stock => OrderByDecimal(source, product => product.Stock, sort.Direction, availabilityThreshold),
            _ => OrderByString(source, product => product.Title, sort.Direction, availabilityThreshold)
        };
    }

    private static IEnumerable<Product> OrderByString(
        IEnumerable<Product> source,
        Func<Product, string?> selector,
        SortDirection direction,
        decimal availabilityThreshold)
    {
        var ordered = source
            .OrderBy(product => product.Stock < availabilityThreshold)
            .ThenBy(product => selector(product) is null);
        ordered = direction == SortDirection.Desc
            ? ordered.ThenByDescending(selector, StringComparer.OrdinalIgnoreCase)
                .ThenByDescending(product => product.Id, StringComparer.OrdinalIgnoreCase)
            : ordered.ThenBy(selector, StringComparer.OrdinalIgnoreCase)
                .ThenBy(product => product.Id, StringComparer.OrdinalIgnoreCase);

        return ordered;
    }

    private static IEnumerable<Product> OrderByNullableDecimal(
        IEnumerable<Product> source,
        Func<Product, decimal?> selector,
        SortDirection direction,
        decimal availabilityThreshold)
    {
        var ordered = source
            .OrderBy(product => product.Stock < availabilityThreshold)
            .ThenBy(product => selector(product) is null);
        ordered = direction == SortDirection.Desc
            ? ordered.ThenByDescending(selector)
                .ThenByDescending(product => product.Id, StringComparer.OrdinalIgnoreCase)
            : ordered.ThenBy(selector)
                .ThenBy(product => product.Id, StringComparer.OrdinalIgnoreCase);

        return ordered;
    }

    private static IEnumerable<Product> OrderByDecimal(
        IEnumerable<Product> source,
        Func<Product, decimal> selector,
        SortDirection direction,
        decimal availabilityThreshold)
    {
        return direction == SortDirection.Desc
            ? source.OrderBy(product => product.Stock < availabilityThreshold)
                .ThenByDescending(selector)
                .ThenByDescending(product => product.Id, StringComparer.OrdinalIgnoreCase)
            : source.OrderBy(product => product.Stock < availabilityThreshold)
                .ThenBy(selector)
                .ThenBy(product => product.Id, StringComparer.OrdinalIgnoreCase);
    }

    private static bool MatchesTitle(
        Product product,
        string normalizedQuery,
        string compactQuery,
        IReadOnlyCollection<string> queryTokens,
        bool requireAllTokens)
    {
        if (string.IsNullOrEmpty(normalizedQuery) && queryTokens.Count == 0)
        {
            return true;
        }

        if (string.IsNullOrEmpty(product.NormalizedTitle))
        {
            return false;
        }

        var normalizedTitle = product.NormalizedTitle;
        var compactTitle = product.NormalizedTitleCompact;

        if (!string.IsNullOrEmpty(normalizedQuery) &&
            normalizedTitle.Contains(normalizedQuery, StringComparison.Ordinal))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(compactQuery) &&
            compactTitle.Contains(compactQuery, StringComparison.Ordinal))
        {
            return true;
        }

        if (queryTokens.Count == 0)
        {
            return false;
        }

        var titleTokens = product.NormalizedTitleTokens;
        if (titleTokens.Count == 0)
        {
            return false;
        }

        var isInitialsQuery = queryTokens.Count > 1 && queryTokens.All(token => token.Length == 1);
        var requireAll = isInitialsQuery || requireAllTokens;

        var containsTokens = requireAll
            ? queryTokens.All(token => normalizedTitle.Contains(token, StringComparison.Ordinal))
            : queryTokens.Any(token => normalizedTitle.Contains(token, StringComparison.Ordinal));

        if (containsTokens)
        {
            return true;
        }

        var wordPrefix = requireAll
            ? queryTokens.All(token => titleTokens.Any(word => word.StartsWith(token, StringComparison.Ordinal)))
            : queryTokens.Any(token => titleTokens.Any(word => word.StartsWith(token, StringComparison.Ordinal)));

        if (wordPrefix)
        {
            return true;
        }

        var orderedLetters = string.Concat(queryTokens);
        if (!string.IsNullOrEmpty(orderedLetters) &&
            compactTitle.Contains(orderedLetters, StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    private static bool IsVisibleProduct(Product? product)
    {
        return product is { IsActive: true, IsSellable: true, ItemType: ItemType.Goods };
    }
}
