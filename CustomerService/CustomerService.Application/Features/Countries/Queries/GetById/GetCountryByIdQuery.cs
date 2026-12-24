using CustomerService.Application.Features.Countries.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Countries.Queries.GetById;

public sealed record GetCountryByIdQuery(Guid Id) : IRequest<CountryDto?>;
