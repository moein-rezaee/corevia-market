using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;

namespace CatalogService.Domain.Ports;

public interface IUnitRepository
{
    Task<IReadOnlyCollection<Unit>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<Unit>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<Unit?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<Unit> CreateAsync(Unit unit, CancellationToken cancellationToken);
    Task<Unit> UpdateAsync(string id, Unit unit, CancellationToken cancellationToken);
    Task DeleteAsync(string id, CancellationToken cancellationToken);
}
