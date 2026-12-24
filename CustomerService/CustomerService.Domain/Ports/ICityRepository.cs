using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;

namespace CustomerService.Domain.Ports;

public interface ICityRepository
{
    Task<IReadOnlyCollection<City>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<City>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<City?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<City>> GetByProvinceAsync(Guid provinceId, CancellationToken cancellationToken);
    Task<City> CreateAsync(City city, CancellationToken cancellationToken);
    Task<City> UpdateAsync(Guid id, City city, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
