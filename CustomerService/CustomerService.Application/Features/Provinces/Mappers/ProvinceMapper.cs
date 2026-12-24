using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Application.Features.Provinces.Dtos;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Provinces.Mappers;

public static class ProvinceMapper
{
    public static ProvinceDto ToDto(Province province, Country country)
    {
        var countryId = Guid.TryParse(country.Id, out var gid) ? gid : Guid.Empty;
        var countryDto = new CountryDto(countryId, country.Name, country.IsoCode);
        return ToDto(province, countryDto);
    }

    public static ProvinceDto ToDto(Province province, CountryDto country)
        => new(Guid.TryParse(province.Id, out var gid) ? gid : Guid.Empty, province.Name, province.Code, country);
}
