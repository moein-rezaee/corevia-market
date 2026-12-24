using System.Linq;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;

namespace CatalogService.Infrastructure.Sepidar;

internal sealed class SepidarStockRepository : IStockRepository
{
    private readonly CatalogDataCache _dataCache;

    public SepidarStockRepository(CatalogDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<Stock>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dataCache.GetStocksAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyCollection<Stock>> GetAllLiveAsync(CancellationToken cancellationToken)
    {
        return await _dataCache.GetLiveStocksAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PagedResult<Stock>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var stocks = await _dataCache.GetStocksAsync(cancellationToken).ConfigureAwait(false);
        var total = stocks.Count;
        var items = stocks.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<Stock>(items, pageNumber, pageSize, total);
    }

    public async Task<Stock?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var stocks = await _dataCache.GetStocksAsync(cancellationToken).ConfigureAwait(false);
        return stocks.FirstOrDefault(stock => string.Equals(stock.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public Task<Stock> CreateAsync(Stock stock, CancellationToken cancellationToken)
        => Task.FromException<Stock>(new NotSupportedException("Stock creation via Sepidar is not supported."));

    public Task<Stock> UpdateAsync(string id, Stock stock, CancellationToken cancellationToken)
        => Task.FromException<Stock>(new NotSupportedException("Stock update via Sepidar is not supported."));

    public Task DeleteAsync(string id, CancellationToken cancellationToken)
        => Task.FromException(new NotSupportedException("Stock deletion via Sepidar is not supported."));
}
