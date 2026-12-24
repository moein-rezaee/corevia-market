namespace CustomerService.Application.Features.Customers.Dtos;

public sealed record CustomerAddressDto(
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

public sealed record CitySummaryDto(
    Guid Id,
    string Name,
    ProvinceSummaryDto? Province);

public sealed record ProvinceSummaryDto(
    Guid Id,
    string Name,
    string? Code,
    CountrySummaryDto? Country);

public sealed record CountrySummaryDto(
    Guid Id,
    string Name,
    string? IsoCode);
