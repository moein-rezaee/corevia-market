using System.Linq;
using CustomerService.Domain.Entities;
using CustomerService.Infrastructure.Sepidar.Helpers;
using CustomerService.Infrastructure.Sepidar.Models;

namespace CustomerService.Infrastructure.Sepidar.Mappers;

internal static class SepidarAdministrativeDivisionsMapper
{
    public static IReadOnlyCollection<Country> MapCountries(IEnumerable<SepidarCountryModel> countries)
        => countries.Select(c => new Country
        {
            Id = SepidarBusinessId.Country(c.Id),
            Name = c.Name,
            IsoCode = c.IsoCode
        }).ToArray();

    public static IReadOnlyCollection<Province> MapProvinces(IEnumerable<SepidarProvinceModel> provinces)
        => provinces.Select(p => new Province
        {
            Id = SepidarBusinessId.Province(p.Id),
            Name = p.Name,
            CountryId = SepidarBusinessId.Country(p.CountryId),
            Code = p.Code
        }).ToArray();

    public static IReadOnlyCollection<City> MapCities(IEnumerable<SepidarCityModel> cities)
        => cities.Select(c => new City
        {
            Id = SepidarBusinessId.City(c.Id),
            Name = c.Name,
            ProvinceId = SepidarBusinessId.Province(c.ProvinceId),
            CountryId = SepidarBusinessId.Country(c.CountryId)
        }).ToArray();
}
