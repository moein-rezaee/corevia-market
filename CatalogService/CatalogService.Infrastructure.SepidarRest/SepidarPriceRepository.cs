using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;

namespace CatalogService.Infrastructure.Sepidar;

internal sealed class SepidarPriceRepository : IPriceRepository
{
    private readonly CatalogDataCache _dataCache;

    public SepidarPriceRepository(CatalogDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<Price>> GetAllAsync(bool applyCurrentFiscalYear, CancellationToken cancellationToken)
    {
        return await _dataCache.GetPricesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyCollection<Price>> GetAllLiveAsync(CancellationToken cancellationToken)
    {
        return await _dataCache.GetLivePricesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PagedResult<Price>> GetPagedAsync(
        PriceFilter filter,
        PriceSort sort,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var prices = await _dataCache.GetPricesAsync(cancellationToken).ConfigureAwait(false);

        IEnumerable<Price> query = prices;

        if (!string.IsNullOrWhiteSpace(filter.SaleTypeId))
        {
            query = query.Where(x => string.Equals(x.SaleTypeId, filter.SaleTypeId, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.ItemId))
        {
            query = query.Where(x => string.Equals(x.ItemId, filter.ItemId, StringComparison.OrdinalIgnoreCase));
        }

        query = sort.Field switch
        {
            PriceSortField.Fee => ApplyOrder(query, x => x.Fee, sort.Direction),
            _ => ApplyOrder(query, x => x.Fee, sort.Direction)
        };

        var total = query.Count();
        var paged = query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<Price>(paged, pageNumber, pageSize, total);
    }

    public async Task<Price?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var prices = await _dataCache.GetPricesAsync(cancellationToken).ConfigureAwait(false);
        return prices.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<Price> ApplyOrder<TKey>(
        IEnumerable<Price> source,
        Func<Price, TKey> keySelector,
        SortDirection direction)
    {
        return direction == SortDirection.Desc
            ? source.OrderByDescending(keySelector)
            : source.OrderBy(keySelector);
    }
}
