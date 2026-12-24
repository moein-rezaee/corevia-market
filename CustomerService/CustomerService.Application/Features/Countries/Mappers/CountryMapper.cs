using CustomerService.Application.Features.Countries.Dtos;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Countries.Mappers;

public static class CountryMapper
{
    public static CountryDto ToDto(Country country)
        => new(Guid.TryParse(country.Id, out var gid) ? gid : Guid.Empty, country.Name, country.IsoCode);

    public static Country ToDomain(CountryDto dto)
        => new()
        {
            Id = dto.Id.ToString(),
            Name = dto.Name,
            IsoCode = dto.IsoCode
        };
}
