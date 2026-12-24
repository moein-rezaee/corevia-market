using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;

namespace CatalogService.Domain.Ports;

public interface ISaleTypeRepository
{
    Task<IReadOnlyCollection<SaleType>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<SaleType>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<SaleType?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<SaleType> CreateAsync(SaleType saleType, CancellationToken cancellationToken);
    Task<SaleType> UpdateAsync(string id, SaleType saleType, CancellationToken cancellationToken);
    Task DeleteAsync(string id, CancellationToken cancellationToken);
}
