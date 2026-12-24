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

internal sealed class SepidarDbProvinceRepository : IProvinceRepository
{
    private readonly SepidarDbContext _context;
    private readonly SepidarDbOptions _options;
    private readonly ILogger<SepidarDbProvinceRepository> _logger;

    public SepidarDbProvinceRepository(
        SepidarDbContext context,
        IOptions<SepidarDbOptions> options,
        ILogger<SepidarDbProvinceRepository> logger)
    {
        _context = context;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Province?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Province, businessId);
        if (providerId is null)
        {
            return null;
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.Province)
            .FirstOrDefaultAsync(cancellationToken);

        return entity is null ? null : LocationMapper.ToProvince(entity);
    }

    public async Task<IReadOnlyCollection<Province>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.Province)
            .ToListAsync(cancellationToken);

        return LocationMapper.ToProvinces(entities);
    }

    public async Task<PagedResult<Province>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var query = _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.Province)
            .OrderBy(l => l.LocationId);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var provinces = LocationMapper.ToProvinces(entities);

        return new PagedResult<Province>(provinces, totalCount, pageNumber, pageSize);
    }

    public async Task<IReadOnlyCollection<Province>> GetByCountryAsync(Guid countryId, CancellationToken cancellationToken)
    {
        var businessId = countryId.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Country, businessId);
        if (providerId is null)
        {
            return Array.Empty<Province>();
        }

        var entities = await _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.Province && l.Parent == providerId.Value)
            .ToListAsync(cancellationToken);

        return LocationMapper.ToProvinces(entities);
    }

    public async Task<Province> CreateAsync(Province province, CancellationToken cancellationToken)
    {
        var countryProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Country, province.CountryId);
        if (!countryProviderId.HasValue)
        {
            throw new BadRequestException("Invalid CountryId");
        }

        var entity = new Models.LocationEntity
        {
            Title = province.Name,
            Code = province.Code,
            Type = _options.DivisionTypes.Province,
            Parent = countryProviderId.Value
        };

        _context.Locations.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return LocationMapper.ToProvince(entity);
    }

    public async Task<Province> UpdateAsync(Guid id, Province province, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Province, businessId);
        if (providerId is null)
        {
            throw new NotFoundException("Province", businessId);
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.Province)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            throw new NotFoundException("Province", businessId);
        }

        entity.Title = province.Name;
        entity.Code = province.Code;

        if (!string.IsNullOrWhiteSpace(province.CountryId))
        {
            var countryProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Country, province.CountryId);
            if (countryProviderId.HasValue)
            {
                entity.Parent = countryProviderId.Value;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return LocationMapper.ToProvince(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Province, businessId);
        if (providerId is null)
        {
            throw new NotFoundException("Province", businessId);
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.Province)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            throw new NotFoundException("Province", businessId);
        }

        _context.Locations.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
