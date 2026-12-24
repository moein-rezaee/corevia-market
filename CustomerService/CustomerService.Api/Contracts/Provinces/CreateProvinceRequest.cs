using CustomerService.Application.Features.Provinces.Commands.Create;

namespace CustomerService.Api.Contracts.Provinces;

public sealed class CreateProvinceRequest
{
    public string Name { get; init; } = string.Empty;
    public Guid CountryId { get; init; }
    public string? Code { get; init; }

    public CreateProvinceCommand ToCommand() => new(Name, CountryId, Code);
}
