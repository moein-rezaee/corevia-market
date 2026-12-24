using CustomerService.Application.Features.Countries.Dtos;

namespace CustomerService.Application.Features.Provinces.Dtos;

public sealed record ProvinceDto(Guid Id, string Name, string? Code, CountryDto Country);
