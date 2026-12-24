using BusinessIdExtension.Core;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.SepidarDB.Data;
using CustomerService.Infrastructure.SepidarDB.Mappers;
using ErrorHandling.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CustomerService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbCustomerPhoneRepository : ICustomerPhoneRepository
{
    private readonly SepidarDbContext _context;
    private readonly SepidarDbOptions _options;
    private readonly ILogger<SepidarDbCustomerPhoneRepository> _logger;

    public SepidarDbCustomerPhoneRepository(
        SepidarDbContext context,
        IOptions<SepidarDbOptions> options,
        ILogger<SepidarDbCustomerPhoneRepository> logger)
    {
        _context = context;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<CustomerPhone?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Phone, businessId);
        if (providerId is null)
        {
            return null;
        }

        var entity = await _context.PartyPhones
            .Where(p => p.PartyPhoneId == providerId.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var customerId = Helpers.SepidarBusinessId.Customer(entity.PartyRef);
        return PartyMapper.ToPhone(customerId, entity);
    }

    public async Task<IReadOnlyCollection<CustomerPhone>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _context.PartyPhones.ToListAsync(cancellationToken);

        return entities.Select(e =>
        {
            var custId = Helpers.SepidarBusinessId.Customer(e.PartyRef);
            return PartyMapper.ToPhone(custId, e);
        }).ToArray();
    }

    public async Task<PagedResult<CustomerPhone>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var query = _context.PartyPhones
            .OrderBy(p => p.PartyPhoneId);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var phones = entities.Select(e =>
        {
            var custId = Helpers.SepidarBusinessId.Customer(e.PartyRef);
            return PartyMapper.ToPhone(custId, e);
        }).ToArray();

        return new PagedResult<CustomerPhone>(phones, totalCount, pageNumber, pageSize);
    }

    public Task<CustomerPhone> CreateAsync(CustomerPhone phone, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("CreateCustomerPhone", "SepidarDB provider does not support phone creation");
    }

    public Task<CustomerPhone> UpdateAsync(Guid id, CustomerPhone phone, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("UpdateCustomerPhone", "SepidarDB provider does not support phone update");
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("DeleteCustomerPhone", "SepidarDB provider does not support phone deletion");
    }
}
