using CustomerService.Application.Features.Countries.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Countries.Queries.GetAll;

public sealed record GetCountriesQuery() : IRequest<IReadOnlyCollection<CountryDto>>;
