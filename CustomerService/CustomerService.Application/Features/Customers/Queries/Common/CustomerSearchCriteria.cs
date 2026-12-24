using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Customers.Queries.Common;

internal sealed record CustomerSearchCriteria(
    CustomerType? CustomerType,
    string? Phone,
    string? Email,
    string? Code,
    string? NationalId,
    string? EconomicCode,
    string? FirstName,
    string? LastName,
    string? Title,
    string? CompanyName);
