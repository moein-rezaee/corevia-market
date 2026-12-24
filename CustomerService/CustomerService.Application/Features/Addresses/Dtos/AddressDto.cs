using CustomerService.Application.Features.Customers.Dtos;

namespace CustomerService.Application.Features.Addresses.Dtos;

public sealed record AddressDto(
    Guid Id,
    Guid? CustomerId,
    string Title,
    bool? IsMain,
    CitySummaryDto? City,
    string Address,
    string? PostalCode,
    string? Description,
    double? Latitude,
    double? Longitude);
