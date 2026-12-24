using System;

namespace CustomerService.Api.Contracts.Me;

public sealed class MeAddressRequest
{
    public string Title { get; init; } = string.Empty;
    public Guid? CityId { get; init; }
    public string Address { get; init; } = string.Empty;
    public string? PostalCode { get; init; }
    public bool? IsMain { get; init; }
    public string? Description { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
}

