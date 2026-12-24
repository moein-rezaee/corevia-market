namespace CustomerService.Domain.Entities;

public sealed record Customer
{
    public string Id { get; init; } = string.Empty;
    public string? Guid { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string? LastName { get; init; }
    public string? CompanyName { get; init; }
    public string? PhoneNumber { get; init; }
    public CustomerType? CustomerType { get; init; }
    public string? Title { get; init; }
    public string? Code { get; init; }
    public DateTimeOffset? BirthDate { get; init; }
    public string? NationalId { get; init; }
    public string? EconomicCode { get; init; }
    public decimal? DiscountRate { get; init; }
    public decimal? AccountingRemainder { get; init; }
    public decimal? RemainderWithoutCheque { get; init; }
    public decimal? QuantityCreditRemainder { get; init; }
    public decimal? CreditRemainder { get; init; }
    public string? Email { get; init; }
    public int? Version { get; init; }
    public IReadOnlyCollection<CustomerAddress> Addresses { get; init; } = Array.Empty<CustomerAddress>();
    public IReadOnlyCollection<CustomerPhone> Phones { get; init; } = Array.Empty<CustomerPhone>();
    public CustomerCategory? Category { get; init; }
    public IReadOnlyCollection<string> CategoryIds { get; init; } = Array.Empty<string>();
}
