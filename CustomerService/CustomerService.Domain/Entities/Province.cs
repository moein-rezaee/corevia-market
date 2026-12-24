namespace CustomerService.Domain.Entities;

public sealed record Province
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string CountryId { get; init; } = string.Empty;
    public string? Code { get; init; }
}
