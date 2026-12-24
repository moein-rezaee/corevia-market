using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;

namespace CustomerService.Domain.Ports;

public interface ICustomerAddressRepository
{
    Task<IReadOnlyCollection<CustomerAddress>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<CustomerAddress>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<CustomerAddress?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CustomerAddress> CreateAsync(CustomerAddress address, CancellationToken cancellationToken);
    Task<CustomerAddress> UpdateAsync(Guid id, CustomerAddress address, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
