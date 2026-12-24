using BusinessIdExtension.Core;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.SepidarDB.Data;
using CustomerService.Infrastructure.SepidarDB.Mappers;
using CustomerService.Infrastructure.SepidarDB.Models;
using ErrorHandling.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CustomerService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbCustomerAddressRepository : ICustomerAddressRepository
{
    private readonly SepidarDbContext _context;
    private readonly SepidarDbOptions _options;
    private readonly ILogger<SepidarDbCustomerAddressRepository> _logger;

    public SepidarDbCustomerAddressRepository(
        SepidarDbContext context,
        IOptions<SepidarDbOptions> options,
        ILogger<SepidarDbCustomerAddressRepository> logger)
    {
        _context = context;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<CustomerAddress?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Address, businessId);

        if (providerId is null)
        {
            // Try to find by GUID
            var entityByGuid = await _context.PartyAddresses
                .Include(a => a.Location)
                .Where(a => a.Guid == businessId)
                .FirstOrDefaultAsync(cancellationToken);

            if (entityByGuid is not null)
            {
                var locsByGuid = await GetLocationsAsync(cancellationToken);
                var customerIdByGuid = Helpers.SepidarBusinessId.Customer(entityByGuid.PartyRef);
                return PartyMapper.ToAddress(customerIdByGuid, entityByGuid, locsByGuid);
            }

            return null;
        }

        var entity = await _context.PartyAddresses
            .Include(a => a.Location)
            .Where(a => a.PartyAddressId == providerId.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var locations = await GetLocationsAsync(cancellationToken);
        var customerId = Helpers.SepidarBusinessId.Customer(entity.PartyRef);

        return PartyMapper.ToAddress(customerId, entity, locations);
    }

    public async Task<IReadOnlyCollection<CustomerAddress>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _context.PartyAddresses
            .Include(a => a.Location)
            .ToListAsync(cancellationToken);

        var locations = await GetLocationsAsync(cancellationToken);

        return entities.Select(e =>
        {
            var custId = Helpers.SepidarBusinessId.Customer(e.PartyRef);
            return PartyMapper.ToAddress(custId, e, locations);
        }).ToArray();
    }

    public async Task<PagedResult<CustomerAddress>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var query = _context.PartyAddresses
            .Include(a => a.Location)
            .OrderBy(a => a.PartyAddressId);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var locations = await GetLocationsAsync(cancellationToken);

        var addresses = entities.Select(e =>
        {
            var custId = Helpers.SepidarBusinessId.Customer(e.PartyRef);
            return PartyMapper.ToAddress(custId, e, locations);
        }).ToArray();

        return new PagedResult<CustomerAddress>(addresses, totalCount, pageNumber, pageSize);
    }

    public Task<CustomerAddress> CreateAsync(CustomerAddress address, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("CreateCustomerAddress", "SepidarDB provider does not support address creation");
    }

    public Task<CustomerAddress> UpdateAsync(Guid id, CustomerAddress address, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("UpdateCustomerAddress", "SepidarDB provider does not support address update");
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("DeleteCustomerAddress", "SepidarDB provider does not support address deletion");
    }

    private async Task<IReadOnlyDictionary<int, LocationEntity>> GetLocationsAsync(CancellationToken cancellationToken)
    {
        var locations = await _context.Locations.ToListAsync(cancellationToken);
        return locations.ToDictionary(l => l.LocationId);
    }
}
