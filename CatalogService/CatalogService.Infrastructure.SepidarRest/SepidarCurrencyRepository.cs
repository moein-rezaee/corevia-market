using System.Linq;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;

namespace CatalogService.Infrastructure.Sepidar;

internal sealed class SepidarCurrencyRepository : ICurrencyRepository
{
    private readonly CatalogDataCache _dataCache;

    public SepidarCurrencyRepository(CatalogDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<Currency>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dataCache.GetCurrenciesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PagedResult<Currency>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var currencies = await _dataCache.GetCurrenciesAsync(cancellationToken).ConfigureAwait(false);
        var total = currencies.Count;
        var items = currencies.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<Currency>(items, pageNumber, pageSize, total);
    }

    public async Task<Currency?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var currencies = await _dataCache.GetCurrenciesAsync(cancellationToken).ConfigureAwait(false);
        return currencies.FirstOrDefault(currency => string.Equals(currency.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public Task<Currency> CreateAsync(Currency currency, CancellationToken cancellationToken)
        => Task.FromException<Currency>(new NotSupportedException("Currency creation via Sepidar is not supported."));

    public Task<Currency> UpdateAsync(string id, Currency currency, CancellationToken cancellationToken)
        => Task.FromException<Currency>(new NotSupportedException("Currency update via Sepidar is not supported."));

    public Task DeleteAsync(string id, CancellationToken cancellationToken)
        => Task.FromException(new NotSupportedException("Currency deletion via Sepidar is not supported."));
}
