using CustomerService.Application.Features.Countries.Commands.Create;

namespace CustomerService.Api.Contracts.Countries;

public sealed class CreateCountryRequest
{
    public string Name { get; init; } = string.Empty;
    public string? IsoCode { get; init; }

    public CreateCountryCommand ToCommand() => new(Name, IsoCode);
}
