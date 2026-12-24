using System.Linq;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;

namespace CatalogService.Infrastructure.Sepidar;

internal sealed class SepidarSaleTypeRepository : ISaleTypeRepository
{
    private readonly CatalogDataCache _dataCache;

    public SepidarSaleTypeRepository(CatalogDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<SaleType>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dataCache.GetSaleTypesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PagedResult<SaleType>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var saleTypes = await _dataCache.GetSaleTypesAsync(cancellationToken).ConfigureAwait(false);
        var total = saleTypes.Count;
        var items = saleTypes.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<SaleType>(items, pageNumber, pageSize, total);
    }

    public async Task<SaleType?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var saleTypes = await _dataCache.GetSaleTypesAsync(cancellationToken).ConfigureAwait(false);
        return saleTypes.FirstOrDefault(saleType => string.Equals(saleType.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public Task<SaleType> CreateAsync(SaleType saleType, CancellationToken cancellationToken)
        => Task.FromException<SaleType>(new NotSupportedException("Sale type creation via Sepidar is not supported."));

    public Task<SaleType> UpdateAsync(string id, SaleType saleType, CancellationToken cancellationToken)
        => Task.FromException<SaleType>(new NotSupportedException("Sale type update via Sepidar is not supported."));

    public Task DeleteAsync(string id, CancellationToken cancellationToken)
        => Task.FromException(new NotSupportedException("Sale type deletion via Sepidar is not supported."));
}
