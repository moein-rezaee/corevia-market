using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;

namespace CustomerService.Domain.Ports;

public interface ICustomerPhoneRepository
{
    Task<IReadOnlyCollection<CustomerPhone>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<CustomerPhone>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<CustomerPhone?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CustomerPhone> CreateAsync(CustomerPhone phone, CancellationToken cancellationToken);
    Task<CustomerPhone> UpdateAsync(Guid id, CustomerPhone phone, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
