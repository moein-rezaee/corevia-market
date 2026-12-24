using CustomerService.Application.Features.Cities.Commands.Update;

namespace CustomerService.Api.Contracts.Cities;

public sealed class UpdateCityRequest
{
    public string Name { get; init; } = string.Empty;
    public Guid ProvinceId { get; init; }
    public Guid CountryId { get; init; }
    public UpdateCityCommand ToCommand(Guid id) => new(id, Name, ProvinceId, CountryId);
}
