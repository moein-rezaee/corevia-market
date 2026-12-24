using CustomerService.Application.Features.Countries.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Countries.Commands.Update;

public sealed record UpdateCountryCommand(Guid Id, string Name, string? IsoCode) : IRequest<CountryDto>;
