using CustomerService.Application.Features.Cities.Dtos;
using CustomerService.Application.Features.Provinces.Dtos;
using CustomerService.Application.Features.Provinces.Mappers;
using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Cities.Mappers;

public static class CityMapper
{
    public static CityDto ToDto(City city, Province? province, Country? country)
    {
        var countryDto = country is not null
            ? new CountryDto(Guid.TryParse(country.Id, out var cg) ? cg : Guid.Empty, country.Name, country.IsoCode)
            : new CountryDto(Guid.Empty, string.Empty, null);

        var provinceDto = province is not null
            ? ProvinceMapper.ToDto(province, countryDto)
            : new ProvinceDto(Guid.Empty, string.Empty, null, countryDto);

        var cityId = Guid.TryParse(city.Id, out var cityGuid) ? cityGuid : Guid.Empty;
        return new CityDto(cityId, city.Name, provinceDto);
    }

    public static CityDto ToDto(City city, ProvinceDto province)
    {
        var cityId = Guid.TryParse(city.Id, out var cityGuid) ? cityGuid : Guid.Empty;
        return new CityDto(cityId, city.Name, province);
    }
}
