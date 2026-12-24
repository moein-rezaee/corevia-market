using System.Linq;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using ErrorHandling.Core.Exceptions;

namespace CustomerService.Infrastructure.Sepidar;

internal sealed class SepidarCustomerCategoryRepository : ICustomerCategoryRepository
{
    private readonly SepidarDataCache _dataCache;

    public SepidarCustomerCategoryRepository(SepidarDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<CustomerCategory>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dataCache.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PagedResult<CustomerCategory>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var categories = await _dataCache.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
        var total = categories.Count;
        var items = categories.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<CustomerCategory>(items, pageNumber, pageSize, total);
    }

    public async Task<CustomerCategory?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var categories = await _dataCache.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
        var idStr = id.ToString();
        return categories.FirstOrDefault(c => string.Equals(c.Id, idStr, StringComparison.OrdinalIgnoreCase));
    }

    public Task<CustomerCategory> CreateAsync(CustomerCategory category, CancellationToken cancellationToken)
        => Task.FromException<CustomerCategory>(new BadRequestException("Category creation is not supported yet.", "category_creation_not_supported"));

    public Task<CustomerCategory> UpdateAsync(Guid id, CustomerCategory category, CancellationToken cancellationToken)
        => Task.FromException<CustomerCategory>(new BadRequestException("Category update is not supported yet.", "category_update_not_supported"));

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        => Task.FromException(new BadRequestException("Category deletion is not supported yet.", "category_deletion_not_supported"));
}
