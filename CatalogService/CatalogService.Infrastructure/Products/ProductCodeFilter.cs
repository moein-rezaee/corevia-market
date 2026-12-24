using CatalogService.Infrastructure.SepidarRest.Search;
using CatalogService.Domain.Entities;

namespace CatalogService.Infrastructure.Products;

/// <summary>
/// The <c>code</c> filter of the paged product list. DirectProductRepository (SepidarDB) used to ignore it, so a request
/// for one product code returned the first page of the whole catalog and a single-product read by corevia-sync never
/// found its product. Same semantics as CachedProductRepository: the normalized code contains the normalized filter.
/// </summary>
public static class ProductCodeFilter
{
	public static IEnumerable<Product> Apply(IEnumerable<Product> source, string? code)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			return source;
		}

		var normalizedCode = TextNormalizer.NormalizeCompact(code);
		if (string.IsNullOrEmpty(normalizedCode))
		{
			return source;
		}

		return source.Where(product =>
			!string.IsNullOrEmpty(product.NormalizedCode) &&
			product.NormalizedCode.Contains(normalizedCode, StringComparison.Ordinal));
	}
}
