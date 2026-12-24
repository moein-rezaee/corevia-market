using CustomerService.Application.Features.Provinces.Commands.Update;

namespace CustomerService.Api.Contracts.Provinces;

public sealed class UpdateProvinceRequest
{
    public string Name { get; init; } = string.Empty;
    public Guid CountryId { get; init; }
    public string? Code { get; init; }

    public UpdateProvinceCommand ToCommand(Guid id) => new(id, Name, CountryId, Code);
}
