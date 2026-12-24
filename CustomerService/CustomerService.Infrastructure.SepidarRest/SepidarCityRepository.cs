using System.Linq;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using ErrorHandling.Core.Exceptions;

namespace CustomerService.Infrastructure.Sepidar;

internal sealed class SepidarCityRepository : ICityRepository
{
    private readonly SepidarDataCache _dataCache;

    public SepidarCityRepository(SepidarDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<City>> GetAllAsync(CancellationToken cancellationToken)
    {
        var (_, _, cities) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        return cities;
    }

    public async Task<PagedResult<City>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var (_, _, rawCities) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        var cities = rawCities ?? Array.Empty<City>();
        var total = cities.Count;
        var items = cities.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<City>(items, pageNumber, pageSize, total);
    }

    public async Task<City?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var (_, _, rawCities) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        var idStr = id.ToString();
        var cities = rawCities ?? Array.Empty<City>();
        return cities.FirstOrDefault(c => string.Equals(c.Id, idStr, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyCollection<City>> GetByProvinceAsync(Guid provinceId, CancellationToken cancellationToken)
    {
        var (_, rawProvinces, rawCities) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        var idStr = provinceId.ToString();
        var provinces = rawProvinces ?? Array.Empty<Province>();
        var targetProvince = provinces.FirstOrDefault(p => string.Equals(p.Id, idStr, StringComparison.OrdinalIgnoreCase));
        if (targetProvince is null) return Array.Empty<City>();
        var cities = rawCities ?? Array.Empty<City>();
        return cities.Where(c => string.Equals(c.ProvinceId, targetProvince.Id, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    public Task<City> CreateAsync(City city, CancellationToken cancellationToken)
        => Task.FromException<City>(new BadRequestException("City creation is not supported yet.", "city_creation_not_supported"));

    public Task<City> UpdateAsync(Guid id, City city, CancellationToken cancellationToken)
        => Task.FromException<City>(new BadRequestException("City update is not supported yet.", "city_update_not_supported"));

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        => Task.FromException(new BadRequestException("City deletion is not supported yet.", "city_deletion_not_supported"));
}
