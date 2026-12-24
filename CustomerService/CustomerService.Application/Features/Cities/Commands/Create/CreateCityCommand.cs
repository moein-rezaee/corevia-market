using CustomerService.Application.Features.Cities.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Cities.Commands.Create;

public sealed record CreateCityCommand(string Name, Guid ProvinceId, Guid CountryId) : IRequest<CityDto>;
