namespace CustomerService.Domain.Entities;

public sealed record Country
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? IsoCode { get; init; }
}
