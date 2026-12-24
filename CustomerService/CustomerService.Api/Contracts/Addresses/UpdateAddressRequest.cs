using CustomerService.Application.Features.Addresses.Commands.Update;

namespace CustomerService.Api.Contracts.Addresses;

public sealed class UpdateAddressRequest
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

    public UpdateAddressCommand ToCommand(Guid id) => new(id, CustomerId, Title, CityId, Address, PostalCode, IsMain, Description, Latitude, Longitude);
}
