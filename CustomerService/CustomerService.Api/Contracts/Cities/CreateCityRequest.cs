using CustomerService.Application.Features.Cities.Commands.Create;

namespace CustomerService.Api.Contracts.Cities;

public sealed class CreateCityRequest
{
    public string Name { get; init; } = string.Empty;
    public Guid ProvinceId { get; init; }
    public Guid CountryId { get; init; }
    public CreateCityCommand ToCommand() => new(Name, ProvinceId, CountryId);
}
