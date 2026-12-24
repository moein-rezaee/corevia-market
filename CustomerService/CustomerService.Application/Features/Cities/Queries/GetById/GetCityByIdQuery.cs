using CustomerService.Application.Features.Cities.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Cities.Queries.GetById;

public sealed record GetCityByIdQuery(Guid Id) : IRequest<CityDto?>;
