using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Application.Common.Configuration;
using CatalogService.Infrastructure.SepidarRest.Search;
using Microsoft.Extensions.Options;

namespace CatalogService.Infrastructure.Products;

/// <summary>
/// Direct product repository for SepidarDB provider.
/// Reads directly from database without caching layer.
/// </summary>
internal sealed class DirectProductRepository : IProductRepository
{
	private readonly IItemRepository _itemRepository;
	private readonly IPriceRepository _priceRepository;
	private readonly IUnitRepository _unitRepository;
	private readonly ISaleTypeRepository _saleTypeRepository;
	private readonly IOptions<ProductVisibilityOptions> _visibilityOptions;

	public DirectProductRepository(
	    IItemRepository itemRepository,
	    IPriceRepository priceRepository,
	    IUnitRepository unitRepository,
	    ISaleTypeRepository saleTypeRepository,
	    IOptions<ProductVisibilityOptions> visibilityOptions)
	{
		_itemRepository = itemRepository;
		_priceRepository = priceRepository;
		_unitRepository = unitRepository;
		_saleTypeRepository = saleTypeRepository;
		_visibilityOptions = visibilityOptions;
	}

	public async Task<PagedResult<Product>> GetPagedAsync(
	    ProductFilter filter,
	    ProductSort sort,
	    int pageNumber,
	    int pageSize,
	    CancellationToken cancellationToken)
	{
		var (items, prices) = await LoadCandidatesAsync(filter, cancellationToken).ConfigureAwait(false);
		var units = await _unitRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
		var saleTypeTitles = await GetSaleTypeTitleLookupAsync(cancellationToken).ConfigureAwait(false);

		Console.WriteLine($"[DirectProductRepository] Items: {items.Count}, Prices: {prices.Count}, Units: {units.Count}");

		// Build products with prices
		var products = BuildProducts(items, prices, units, saleTypeTitles);

		Console.WriteLine($"[DirectProductRepository] Built Products: {products.Count}");

		IEnumerable<Product> query = products;

		query = ApplyFilters(query, filter);
		var availabilityThreshold = Math.Max(0m, _visibilityOptions.Value.MinimumStock);
		query = ApplySorting(query, sort, availabilityThreshold);

		var total = query.Count();
		var paged = query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
		Console.WriteLine($"[DirectProductRepository] Total: {total}, Paged: {paged.Length}");
		return new PagedResult<Product>(paged, pageNumber, pageSize, total);
	}

	/// <summary>
	/// A code lookup (the sync engine's per-event read) loads only the matching items and
	/// their prices; everything else, or a lookup that finds nothing, reads the full catalog
	/// so the normalised matching rules stay authoritative.
	/// </summary>
	private async Task<(IReadOnlyCollection<Item> Items, IReadOnlyCollection<Price> Prices)> LoadCandidatesAsync(
		ProductFilter filter,
		CancellationToken cancellationToken)
	{
		if (!string.IsNullOrWhiteSpace(filter.Code))
		{
			var matched = await _itemRepository.FindByCodeAsync(filter.Code, filter.StockId, filter.ApplyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
			if (matched is { Count: > 0 })
			{
				var matchedPrices = await _priceRepository.GetForItemsAsync(matched.Select(item => item.Id).ToArray(), filter.ApplyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
				if (matchedPrices is not null)
				{
					return (matched, matchedPrices);
				}
			}
		}

		var items = await _itemRepository.GetAllAsync(filter.StockId, filter.ApplyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
		var prices = await _priceRepository.GetAllAsync(filter.ApplyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
		return (items, prices);
	}

	public async Task<Product?> GetByIdAsync(string id, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		var item = await _itemRepository.GetByIdAsync(id, stockId, applyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
		if (item is null)
		{
			return null;
		}

		var prices = await _priceRepository.GetAllAsync(applyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
		var units = await _unitRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
		var saleTypeTitles = await GetSaleTypeTitleLookupAsync(cancellationToken).ConfigureAwait(false);

		var itemPrices = prices.Where(p => p.ItemId == id).ToList();
		var product = BuildProduct(item, itemPrices, units, saleTypeTitles);

		return product;
	}

	public async Task<Product?> GetByCodeAsync(string code, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		var normalizedCode = TextNormalizer.NormalizeCompact(code);
		if (string.IsNullOrWhiteSpace(normalizedCode))
		{
			return null;
		}

		var items = await _itemRepository.GetAllAsync(stockId, applyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
		var matchedItem = items.FirstOrDefault(item =>
			string.Equals(TextNormalizer.NormalizeCompact(item.Code), normalizedCode, StringComparison.Ordinal));

		if (matchedItem is null)
		{
			return null;
		}

		var prices = await _priceRepository.GetAllAsync(applyCurrentFiscalYear, cancellationToken).ConfigureAwait(false);
		var units = await _unitRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
		var saleTypeTitles = await GetSaleTypeTitleLookupAsync(cancellationToken).ConfigureAwait(false);
		var itemPrices = prices.Where(p => p.ItemId == matchedItem.Id).ToList();
		return BuildProduct(matchedItem, itemPrices, units, saleTypeTitles);
	}

	public async Task<IReadOnlyCollection<Product>> GetAllAsync(CancellationToken cancellationToken)
	{
		var items = await _itemRepository.GetAllAsync(stockId: null, applyCurrentFiscalYear: false, cancellationToken: cancellationToken).ConfigureAwait(false);
		var prices = await _priceRepository.GetAllAsync(applyCurrentFiscalYear: false, cancellationToken: cancellationToken).ConfigureAwait(false);
		var units = await _unitRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
		var saleTypeTitles = await GetSaleTypeTitleLookupAsync(cancellationToken).ConfigureAwait(false);

		var products = BuildProducts(items, prices, units, saleTypeTitles)
			.ToArray();

		return products;
	}

	private async Task<IReadOnlyDictionary<string, string>> GetSaleTypeTitleLookupAsync(CancellationToken cancellationToken)
	{
		var saleTypes = await _saleTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
		return saleTypes.ToDictionary(st => st.Id, st => st.Title, StringComparer.OrdinalIgnoreCase);
	}

	private static IReadOnlyList<Product> BuildProducts(
	    IReadOnlyCollection<Item> items,
	    IReadOnlyCollection<Price> prices,
	    IReadOnlyCollection<Unit> units,
	    IReadOnlyDictionary<string, string> saleTypeTitles)
	{
		var pricesByItem = prices
		    .GroupBy(p => p.ItemId)
		    .ToDictionary(g => g.Key, g => g.ToList());

		return items
		    .Select(item => BuildProduct(item, pricesByItem.GetValueOrDefault(item.Id) ?? new List<Price>(), units, saleTypeTitles))
		    .ToList();
	}

	private static Product BuildProduct(
	    Item item,
	    IReadOnlyCollection<Price> prices,
	    IReadOnlyCollection<Unit> units,
	    IReadOnlyDictionary<string, string> saleTypeTitles)
	{
		var displayPrice = prices.Any() ? prices.Max(p => p.Fee) : (decimal?)null;
		var maxPrice = prices.Any() ? prices.Max(p => p.Fee) : (decimal?)null;

		var unitTitle = item.PrimaryUnitId is not null
		    ? units.FirstOrDefault(u => u.Id == item.PrimaryUnitId)?.Title ?? string.Empty
		    : string.Empty;

		var productPrices = prices
			.OrderByDescending(p => p.Fee)
			.Select(p => new ProductPrice
		{
			Value = p.Fee,
			Currency = p.CurrencyId,
			SaleType = saleTypeTitles.TryGetValue(p.SaleTypeId, out var saleTypeTitle) ? saleTypeTitle : string.Empty,
			SaleTypeId = string.IsNullOrEmpty(p.SaleTypeId) ? null : Guid.TryParse(p.SaleTypeId, out var stId) ? stId : null,
			UnitId = string.IsNullOrEmpty(p.UnitId) ? null : Guid.TryParse(p.UnitId, out var uId) ? uId : null
		}).ToList();

		return new Product
		{
			Id = item.Id,
			Code = item.Code,
			Title = item.Title,
			NormalizedTitle = TextNormalizer.Normalize(item.Title),
			NormalizedTitleCompact = TextNormalizer.NormalizeCompact(item.Title),
			NormalizedTitleTokens = TextNormalizer.Tokenize(item.Title).ToList(),
			NormalizedCode = TextNormalizer.NormalizeCompact(item.Code),
			UnitTitle = unitTitle,
			Weight = item.Weight,
			Volume = item.Volume,
			Stock = item.TotalInventory,
			HasStockSourceValue = item.HasStockSourceValue,
			ConsumerFee = maxPrice,
			MinPrice = displayPrice,
			MaxPrice = maxPrice,
			Prices = productPrices,
			IsActive = item.IsActive,
			IsSellable = item.IsSellable,
			// Bug found 2026-09-10 (live mass-deletion incident, charmsho): this
			// property was never set here, so it silently defaulted to false for
			// every product built through this path (paged list, GetById,
			// GetByCode, GetAll - BuildProduct/BuildProducts is the only place a
			// Product is constructed). ProductMapper.ToDto reports BrokerSellable
			// (not IsSellable) as the API's "brokerSellable" field, which
			// corevia-sync's CatalogProductProvider reads as the sync engine's
			// only sellability signal - so every non-Parent item looked
			// permanently unsellable to the sync regardless of its real Sepidar
			// data, and a full reconcile pass (ForceAll=true) deleted almost the
			// entire WooCommerce catalog as "out of scope" before this was caught
			// and the run was killed. BrokerSellable and IsSellable are the same
			// underlying concept here (see SepidarDB's own ItemMapper, which maps
			// both names to the same entity.Sellable column) - no distinct
			// "broker" business meaning exists in this provider.
			BrokerSellable = item.IsSellable,
			ItemType = item.Type,
			TaxRate = item.TaxRate,
			DutyRate = item.DutyRate
		};
	}

	private static IEnumerable<Product> ApplyFilters(IEnumerable<Product> source, ProductFilter filter)
	{
		source = ProductCodeFilter.Apply(source, filter.Code);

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
		var ordered = source.OrderBy(product => product.Stock < availabilityThreshold);

		return sort.Field switch
		{
			ProductSortField.Title => ThenByString(ordered, product => product.Title, sort.Direction),
			ProductSortField.Code => ThenByString(ordered, product => product.Code, sort.Direction),
			ProductSortField.PriceValue => ThenByNullableDecimal(ordered, product => product.MinPrice, sort.Direction),
			ProductSortField.Weight => ThenByNullableDecimal(ordered, product => product.Weight, sort.Direction),
			ProductSortField.Volume => ThenByNullableDecimal(ordered, product => product.Volume, sort.Direction),
			ProductSortField.TaxRate => ThenByNullableDecimal(ordered, product => product.TaxRate, sort.Direction),
			ProductSortField.DutyRate => ThenByNullableDecimal(ordered, product => product.DutyRate, sort.Direction),
			ProductSortField.Stock => ThenByDecimal(ordered, product => product.Stock, sort.Direction),
			_ => ThenByString(ordered, product => product.Title, sort.Direction)
		};
	}

	private static IEnumerable<Product> ThenByString(
	    IOrderedEnumerable<Product> ordered,
	    Func<Product, string?> selector,
	    SortDirection direction)
	{
		ordered = ordered.ThenBy(product => selector(product) is null);
		ordered = direction == SortDirection.Desc
		    ? ordered.ThenByDescending(selector, StringComparer.OrdinalIgnoreCase)
		        .ThenByDescending(product => product.Id, StringComparer.OrdinalIgnoreCase)
		    : ordered.ThenBy(selector, StringComparer.OrdinalIgnoreCase)
		        .ThenBy(product => product.Id, StringComparer.OrdinalIgnoreCase);

		return ordered;
	}

	private static IEnumerable<Product> ThenByNullableDecimal(
	    IOrderedEnumerable<Product> ordered,
	    Func<Product, decimal?> selector,
	    SortDirection direction)
	{
		ordered = ordered.ThenBy(product => selector(product) is null);
		ordered = direction == SortDirection.Desc
		    ? ordered.ThenByDescending(selector)
		        .ThenByDescending(product => product.Id, StringComparer.OrdinalIgnoreCase)
		    : ordered.ThenBy(selector)
		        .ThenBy(product => product.Id, StringComparer.OrdinalIgnoreCase);

		return ordered;
	}

	private static IEnumerable<Product> ThenByDecimal(
	    IOrderedEnumerable<Product> ordered,
	    Func<Product, decimal> selector,
	    SortDirection direction)
	{
		return direction == SortDirection.Desc
		    ? ordered.ThenByDescending(selector)
		        .ThenByDescending(product => product.Id, StringComparer.OrdinalIgnoreCase)
		    : ordered.ThenBy(selector)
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
}
