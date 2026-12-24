using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;

namespace CustomerService.Domain.Ports;

public interface ICountryRepository
{
    Task<IReadOnlyCollection<Country>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<Country>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<Country?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Country> CreateAsync(Country country, CancellationToken cancellationToken);
    Task<Country> UpdateAsync(Guid id, Country country, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
