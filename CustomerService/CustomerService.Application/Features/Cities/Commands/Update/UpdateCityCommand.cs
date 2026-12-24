using CustomerService.Application.Features.Cities.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Cities.Commands.Update;

public sealed record UpdateCityCommand(Guid Id, string Name, Guid ProvinceId, Guid CountryId) : IRequest<CityDto>;
