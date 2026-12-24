using CustomerService.Application.Features.Countries.Commands.Update;

namespace CustomerService.Api.Contracts.Countries;

public sealed class UpdateCountryRequest
{
    public string Name { get; init; } = string.Empty;
    public string? IsoCode { get; init; }

    public UpdateCountryCommand ToCommand(Guid id) => new(id, Name, IsoCode);
}
