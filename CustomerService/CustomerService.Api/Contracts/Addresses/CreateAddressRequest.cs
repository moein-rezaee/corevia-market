using CustomerService.Application.Features.Addresses.Commands.Create;

namespace CustomerService.Api.Contracts.Addresses;

public sealed class CreateAddressRequest
{
    public Guid? CustomerId { get; init; }
    public string Title { get; init; } = string.Empty;
    public Guid? CityId { get; init; }
    public string Address { get; init; } = string.Empty;
    public string? PostalCode { get; init; }
    public bool? IsMain { get; init; }
    public string? Description { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }

    public CreateAddressCommand ToCommand() => new(CustomerId, Title, CityId, Address, PostalCode, IsMain, Description, Latitude, Longitude);
}
