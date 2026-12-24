using System.Linq;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using ErrorHandling.Core.Exceptions;

namespace CustomerService.Infrastructure.Sepidar;

internal sealed class SepidarProvinceRepository : IProvinceRepository
{
    private readonly SepidarDataCache _dataCache;

    public SepidarProvinceRepository(SepidarDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<Province>> GetAllAsync(CancellationToken cancellationToken)
    {
        var (_, provinces, _) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        return provinces;
    }

    public async Task<PagedResult<Province>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var (_, rawProvinces, _) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        var provinces = rawProvinces ?? Array.Empty<Province>();
        var total = provinces.Count;
        var items = provinces.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<Province>(items, pageNumber, pageSize, total);
    }

    public async Task<Province?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var (_, rawProvinces, _) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        var idStr = id.ToString();
        var provinces = rawProvinces ?? Array.Empty<Province>();
        return provinces.FirstOrDefault(p => string.Equals(p.Id, idStr, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyCollection<Province>> GetByCountryAsync(Guid countryId, CancellationToken cancellationToken)
    {
        var (rawCountries, rawProvinces, _) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        var idStr = countryId.ToString();
        var countries = rawCountries ?? Array.Empty<Country>();
        var target = countries.FirstOrDefault(c => string.Equals(c.Id, idStr, StringComparison.OrdinalIgnoreCase));
        if (target is null) return Array.Empty<Province>();
        var provinces = rawProvinces ?? Array.Empty<Province>();
        return provinces.Where(p => string.Equals(p.CountryId, target.Id, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    public Task<Province> CreateAsync(Province province, CancellationToken cancellationToken)
        => Task.FromException<Province>(new BadRequestException("Province creation is not supported yet.", "province_creation_not_supported"));

    public Task<Province> UpdateAsync(Guid id, Province province, CancellationToken cancellationToken)
        => Task.FromException<Province>(new BadRequestException("Province update is not supported yet.", "province_update_not_supported"));

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        => Task.FromException(new BadRequestException("Province deletion is not supported yet.", "province_deletion_not_supported"));
}
