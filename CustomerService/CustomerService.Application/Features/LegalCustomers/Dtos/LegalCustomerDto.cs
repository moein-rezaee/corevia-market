using CustomerService.Application.Features.Customers.Dtos;

namespace CustomerService.Application.Features.LegalCustomers.Dtos;

public sealed record LegalCustomerDto(
    Guid Id,
    string Title,
    string? CompanyName,
    string? Code,
    string? EconomicCode,
    string? Email,
    decimal? DiscountRate,
    decimal? AccountingRemainder,
    decimal? RemainderWithoutCheque,
    decimal? QuantityCreditRemainder,
    decimal? CreditRemainder,
    int? Version,
    CustomerCategoryDto? Category,
    IReadOnlyCollection<CustomerAddressDto> Addresses,
    IReadOnlyCollection<CustomerPhoneDto> Phones);
