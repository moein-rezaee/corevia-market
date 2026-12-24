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

internal sealed class SepidarDbCityRepository : ICityRepository
{
    private readonly SepidarDbContext _context;
    private readonly SepidarDbOptions _options;
    private readonly ILogger<SepidarDbCityRepository> _logger;

    public SepidarDbCityRepository(
        SepidarDbContext context,
        IOptions<SepidarDbOptions> options,
        ILogger<SepidarDbCityRepository> logger)
    {
        _context = context;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<City?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.City, businessId);
        if (providerId is null)
        {
            return null;
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.City)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            return null;
        }

        var provinces = await GetProvincesAsync(cancellationToken);
        return LocationMapper.ToCity(entity, entity.Parent.HasValue && provinces.TryGetValue(entity.Parent.Value, out var p) ? p : null);
    }

    public async Task<IReadOnlyCollection<City>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.City)
            .ToListAsync(cancellationToken);

        var provinces = await GetProvincesAsync(cancellationToken);
        return LocationMapper.ToCities(entities, provinces);
    }

    public async Task<PagedResult<City>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var query = _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.City)
            .OrderBy(l => l.LocationId);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var provinces = await GetProvincesAsync(cancellationToken);
        var cities = LocationMapper.ToCities(entities, provinces);

        return new PagedResult<City>(cities, totalCount, pageNumber, pageSize);
    }

    public async Task<IReadOnlyCollection<City>> GetByProvinceAsync(Guid provinceId, CancellationToken cancellationToken)
    {
        var businessId = provinceId.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Province, businessId);
        if (providerId is null)
        {
            return Array.Empty<City>();
        }

        var entities = await _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.City && l.Parent == providerId.Value)
            .ToListAsync(cancellationToken);

        var provinces = await GetProvincesAsync(cancellationToken);
        return LocationMapper.ToCities(entities, provinces);
    }

    public async Task<City> CreateAsync(City city, CancellationToken cancellationToken)
    {
        var provinceProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Province, city.ProvinceId);
        if (!provinceProviderId.HasValue)
        {
            throw new BadRequestException("Invalid ProvinceId");
        }

        var entity = new LocationEntity
        {
            Title = city.Name,
            Type = _options.DivisionTypes.City,
            Parent = provinceProviderId.Value
        };

        _context.Locations.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        var provinces = await GetProvincesAsync(cancellationToken);
        return LocationMapper.ToCity(entity, provinces.TryGetValue(entity.Parent.Value, out var p) ? p : null);
    }

    public async Task<City> UpdateAsync(Guid id, City city, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.City, businessId);
        if (providerId is null)
        {
            throw new NotFoundException("City", businessId);
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.City)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            throw new NotFoundException("City", businessId);
        }

        entity.Title = city.Name;

        if (!string.IsNullOrWhiteSpace(city.ProvinceId))
        {
            var provinceProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Province, city.ProvinceId);
            if (provinceProviderId.HasValue)
            {
                entity.Parent = provinceProviderId.Value;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        var provinces = await GetProvincesAsync(cancellationToken);
        return LocationMapper.ToCity(entity, entity.Parent.HasValue && provinces.TryGetValue(entity.Parent.Value, out var p) ? p : null);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.City, businessId);
        if (providerId is null)
        {
            throw new NotFoundException("City", businessId);
        }

        var entity = await _context.Locations
            .Where(l => l.LocationId == providerId.Value && l.Type == _options.DivisionTypes.City)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            throw new NotFoundException("City", businessId);
        }

        _context.Locations.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyDictionary<int, LocationEntity>> GetProvincesAsync(CancellationToken cancellationToken)
    {
        var provinces = await _context.Locations
            .Where(l => l.Type == _options.DivisionTypes.Province)
            .ToListAsync(cancellationToken);

        return provinces.ToDictionary(p => p.LocationId);
    }
}
