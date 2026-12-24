using System.Linq;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using ErrorHandling.Core.Exceptions;

namespace CustomerService.Infrastructure.Sepidar;

internal sealed class SepidarCountryRepository : ICountryRepository
{
    private readonly SepidarDataCache _dataCache;

    public SepidarCountryRepository(SepidarDataCache dataCache)
    {
        _dataCache = dataCache;
    }

    public async Task<IReadOnlyCollection<Country>> GetAllAsync(CancellationToken cancellationToken)
    {
        var (countries, _, _) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        return countries;
    }

    public async Task<PagedResult<Country>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var (rawCountries, _, _) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        var countries = rawCountries ?? Array.Empty<Country>();
        var total = countries.Count;
        var items = countries.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToArray();
        return new PagedResult<Country>(items, pageNumber, pageSize, total);
    }

    public async Task<Country?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var (rawCountries, _, _) = await _dataCache.GetAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
        var idStr = id.ToString();
        var countries = rawCountries ?? Array.Empty<Country>();
        return countries.FirstOrDefault(c => string.Equals(c.Id, idStr, StringComparison.OrdinalIgnoreCase));
    }

    public Task<Country> CreateAsync(Country country, CancellationToken cancellationToken)
        => Task.FromException<Country>(new BadRequestException("Country creation is not supported yet.", "country_creation_not_supported"));

    public Task<Country> UpdateAsync(Guid id, Country country, CancellationToken cancellationToken)
        => Task.FromException<Country>(new BadRequestException("Country update is not supported yet.", "country_update_not_supported"));

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        => Task.FromException(new BadRequestException("Country deletion is not supported yet.", "country_deletion_not_supported"));
}
