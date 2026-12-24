using CustomerService.Application.Features.Addresses.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Addresses.Commands.Update;

public sealed record UpdateAddressCommand(
    Guid Id,
    Guid? CustomerId,
    string Title,
    Guid? CityId,
    string Address,
    string? PostalCode,
    bool? IsMain,
    string? Description,
    double? Latitude,
    double? Longitude) : IRequest<AddressDto>;
