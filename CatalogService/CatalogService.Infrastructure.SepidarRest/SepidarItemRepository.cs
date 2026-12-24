using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;

namespace CatalogService.Infrastructure.Sepidar;

internal sealed class SepidarItemRepository(CatalogDataCache dataCache) : IItemRepository
{
	private readonly CatalogDataCache _dataCache = dataCache;

	public async Task<PagedResult<Item>> GetPagedAsync(
	    ItemFilter filter,
	    ItemSort sort,
	    int pageNumber,
	    int pageSize,
	    CancellationToken cancellationToken)
	{
		var items = await _dataCache.GetItemsAsync(cancellationToken).ConfigureAwait(false);

		// فقط آیتم‌های فعال و قابل فروش را برگردان
		IEnumerable<Item> query = items.Where(x => x.IsActive && x.IsSellable);

		if (!string.IsNullOrWhiteSpace(filter.Title))
		{
			query = query.Where(x => x.Title.Contains(filter.Title, StringComparison.OrdinalIgnoreCase));
		}

		if (!string.IsNullOrWhiteSpace(filter.Code))
		{
			query = query.Where(x => string.Equals(x.Code, filter.Code, StringComparison.OrdinalIgnoreCase));
		}

		if (!string.IsNullOrWhiteSpace(filter.Barcode))
		{
			query = query.Where(x => string.Equals(x.Barcode, filter.Barcode, StringComparison.OrdinalIgnoreCase));
		}

		// فیلترهای اضافی IsActive و IsSellable را نادیده می‌گیریم چون همیشه true هستند

		query = sort.Field switch
		{
			ItemSortField.Code => ApplyOrder(query, x => x.Code, sort.Direction),
			ItemSortField.Barcode => ApplyOrder(query, x => x.Barcode, sort.Direction),
			_ => ApplyOrder(query, x => x.Title, sort.Direction)
		};

		var total = query.Count();
		var itemsPage = query
		    .Skip((pageNumber - 1) * pageSize)
		    .Take(pageSize)
		    .ToArray();

		return new PagedResult<Item>(itemsPage, pageNumber, pageSize, total);
	}

	public async Task<Item?> GetByIdAsync(string id, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		var items = await _dataCache.GetItemsAsync(cancellationToken).ConfigureAwait(false);
		var item = items.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));

		// فقط آیتم‌های فعال و قابل فروش را برگردان
		return item is { IsActive: true, IsSellable: true } ? item : null;
	}

	public async Task<Item?> GetByCodeAsync(string code, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			return null;
		}

		var normalizedCode = code.Trim();
		var items = await _dataCache.GetItemsAsync(cancellationToken).ConfigureAwait(false);
		return items.FirstOrDefault(item =>
		    !string.IsNullOrWhiteSpace(item.Code) &&
		    string.Equals(item.Code.Trim(), normalizedCode, StringComparison.OrdinalIgnoreCase));
	}

	public async Task<IReadOnlyCollection<Item>> GetAllAsync(string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken)
	{
		return await _dataCache.GetItemsAsync(cancellationToken).ConfigureAwait(false);
	}

	public async Task<IReadOnlyCollection<Item>> GetAllLiveAsync(CancellationToken cancellationToken)
	{
		return await _dataCache.GetLiveItemsAsync(cancellationToken).ConfigureAwait(false);
	}

	private static IEnumerable<Item> ApplyOrder<TKey>(
	    IEnumerable<Item> source,
	    Func<Item, TKey> keySelector,
	    SortDirection direction)
	{
		return direction == SortDirection.Desc
		    ? source.OrderByDescending(keySelector)
		    : source.OrderBy(keySelector);
	}
}
