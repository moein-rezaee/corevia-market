using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;

namespace CustomerService.Domain.Ports;

public interface IProvinceRepository
{
    Task<IReadOnlyCollection<Province>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<Province>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<Province?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Province>> GetByCountryAsync(Guid countryId, CancellationToken cancellationToken);
    Task<Province> CreateAsync(Province province, CancellationToken cancellationToken);
    Task<Province> UpdateAsync(Guid id, Province province, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
