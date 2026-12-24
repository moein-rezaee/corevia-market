using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;

namespace CatalogService.Domain.Ports;

public interface IStockRepository
{
    //TODO: add first or default methods
    Task<IReadOnlyCollection<Stock>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Stock>> GetAllLiveAsync(CancellationToken cancellationToken);
    Task<PagedResult<Stock>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<Stock?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<Stock> CreateAsync(Stock stock, CancellationToken cancellationToken);
    Task<Stock> UpdateAsync(string id, Stock stock, CancellationToken cancellationToken);
    Task DeleteAsync(string id, CancellationToken cancellationToken);
}
