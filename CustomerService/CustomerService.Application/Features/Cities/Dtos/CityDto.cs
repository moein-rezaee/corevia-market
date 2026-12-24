using CustomerService.Application.Features.Provinces.Dtos;

namespace CustomerService.Application.Features.Cities.Dtos;

public sealed record CityDto(Guid Id, string Name, ProvinceDto Province);
