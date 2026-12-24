using System.Linq;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;

namespace CatalogService.Infrastructure.Sepidar;

internal sealed class SepidarUnitRepository : IUnitRepository
{
    private readonly CatalogDataCache _dataCache;

    public SepidarUnitRepository(CatalogDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<Unit>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dataCache.GetUnitsAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PagedResult<Unit>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var units = await _dataCache.GetUnitsAsync(cancellationToken).ConfigureAwait(false);
        var total = units.Count;
        var items = units.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<Unit>(items, pageNumber, pageSize, total);
    }

    public async Task<Unit?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var units = await _dataCache.GetUnitsAsync(cancellationToken).ConfigureAwait(false);
        return units.FirstOrDefault(unit => string.Equals(unit.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public Task<Unit> CreateAsync(Unit unit, CancellationToken cancellationToken)
        => Task.FromException<Unit>(new NotSupportedException("Unit creation via Sepidar is not supported."));

    public Task<Unit> UpdateAsync(string id, Unit unit, CancellationToken cancellationToken)
        => Task.FromException<Unit>(new NotSupportedException("Unit update via Sepidar is not supported."));

    public Task DeleteAsync(string id, CancellationToken cancellationToken)
        => Task.FromException(new NotSupportedException("Unit deletion via Sepidar is not supported."));
}
