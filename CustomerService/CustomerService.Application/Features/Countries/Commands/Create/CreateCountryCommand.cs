using CustomerService.Application.Features.Countries.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Countries.Commands.Create;

public sealed record CreateCountryCommand(string Name, string? IsoCode) : IRequest<CountryDto>;
