using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;

namespace CustomerService.Domain.Ports;

public interface ICustomerCategoryRepository
{
    Task<IReadOnlyCollection<CustomerCategory>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<CustomerCategory>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<CustomerCategory?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CustomerCategory> CreateAsync(CustomerCategory category, CancellationToken cancellationToken);
    Task<CustomerCategory> UpdateAsync(Guid id, CustomerCategory category, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
