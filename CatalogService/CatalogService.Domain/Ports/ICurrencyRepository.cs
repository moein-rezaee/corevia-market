using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;

namespace CatalogService.Domain.Ports;

public interface ICurrencyRepository
{
    Task<IReadOnlyCollection<Currency>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<Currency>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<Currency?> GetByIdAsync(string id, CancellationToken cancellationToken);
    Task<Currency> CreateAsync(Currency currency, CancellationToken cancellationToken);
    Task<Currency> UpdateAsync(string id, Currency currency, CancellationToken cancellationToken);
    Task DeleteAsync(string id, CancellationToken cancellationToken);
}
