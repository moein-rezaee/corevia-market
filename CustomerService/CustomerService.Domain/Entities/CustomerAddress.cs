namespace CustomerService.Domain.Entities;

public sealed record CustomerAddress
{
    public string Id { get; init; } = string.Empty;
    public string? CustomerId { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool? IsMain { get; init; }
    public string? CityId { get; init; }
    public string? CityName { get; init; }
    public string? ProvinceId { get; init; }
    public string? ProvinceName { get; init; }
    public string? CountryId { get; init; }
    public string? CountryName { get; init; }
    public string Address { get; init; } = string.Empty;
    public string? PostalCode { get; init; }
    public string? Description { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public City? City { get; init; }
    public Province? Province { get; init; }
    public Country? Country { get; init; }
}
