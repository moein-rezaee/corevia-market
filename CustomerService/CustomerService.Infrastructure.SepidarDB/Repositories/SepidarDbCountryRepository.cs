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

internal sealed class SepidarDbCountryRepository : ICountryRepository
{
    private readonly SepidarDbContext _context;
    private readonly SepidarDbOptions _options;
    private readonly ILogger<SepidarDbCountryRepository> _logger;

    public SepidarDbCountryRepository(
        SepidarDbContext context,
        IOptions<SepidarDbOptions> options,
        ILogger<SepidarDbCountryRepository> logger)
    {
        _context = context;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Country?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Country, businessId);
        if (providerId is null)
        {
            return null;
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.Country)
            .FirstOrDefaultAsync(cancellationToken);

        return entity is null ? null : LocationMapper.ToCountry(entity);
    }

    public async Task<IReadOnlyCollection<Country>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.Country)
            .ToListAsync(cancellationToken);

        return LocationMapper.ToCountries(entities);
    }

    public async Task<PagedResult<Country>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var query = _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.Country)
            .OrderBy(l => l.LocationId);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var countries = LocationMapper.ToCountries(entities);

        return new PagedResult<Country>(countries, totalCount, pageNumber, pageSize);
    }

    public async Task<Country> CreateAsync(Country country, CancellationToken cancellationToken)
    {
        var entity = new Models.LocationEntity
        {
            Title = country.Name,
            Code = country.IsoCode,
            Type = _options.DivisionTypes.Country
        };

        _context.Locations.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return LocationMapper.ToCountry(entity);
    }

    public async Task<Country> UpdateAsync(Guid id, Country country, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Country, businessId);
        if (providerId is null)
        {
            throw new NotFoundException("Country", businessId);
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.Country)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            throw new NotFoundException("Country", businessId);
        }

        entity.Title = country.Name;
        entity.Code = country.IsoCode;

        await _context.SaveChangesAsync(cancellationToken);

        return LocationMapper.ToCountry(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Country, businessId);
        if (providerId is null)
        {
            throw new NotFoundException("Country", businessId);
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.Country)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            throw new NotFoundException("Country", businessId);
        }

        _context.Locations.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
