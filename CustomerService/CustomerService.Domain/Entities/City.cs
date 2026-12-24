namespace CustomerService.Domain.Entities;

public sealed record City
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ProvinceId { get; init; } = string.Empty;
    public string CountryId { get; init; } = string.Empty;
}
