using System;
using CustomerService.Domain.Entities;

namespace CustomerService.Api.Contracts.Me;

public sealed class MeCustomerRequest
{
    public string FirstName { get; init; } = string.Empty;
    public string? LastName { get; init; }
    public string? CompanyName { get; init; }
    public string? Email { get; init; }
    public string? NationalId { get; init; }
    public string? EconomicCode { get; init; }
    public Guid? CategoryId { get; init; }
    public CustomerType? CustomerType { get; init; }
}
