using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;

namespace CatalogService.Domain.Ports;

public interface IProductRepository
{
    Task<PagedResult<Product>> GetPagedAsync(
        ProductFilter filter,
        ProductSort sort,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);

    Task<Product?> GetByIdAsync(string id, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken);
    Task<Product?> GetByCodeAsync(string code, string? stockId, bool applyCurrentFiscalYear, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Product>> GetAllAsync(CancellationToken cancellationToken);
}
