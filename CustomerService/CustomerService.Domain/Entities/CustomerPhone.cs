namespace CustomerService.Domain.Entities;

public sealed record CustomerPhone
{
    public string Id { get; init; } = string.Empty;
    public string? CustomerId { get; init; }
    public string Number { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
    public string? Description { get; init; }
    public CustomerPhoneType? Type { get; init; }
}
