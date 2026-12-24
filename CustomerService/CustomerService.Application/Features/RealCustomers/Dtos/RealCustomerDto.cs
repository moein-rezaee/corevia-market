using CustomerService.Application.Features.Customers.Dtos;

namespace CustomerService.Application.Features.RealCustomers.Dtos;

public sealed record RealCustomerDto(
    Guid Id,
    string FirstName,
    string? LastName,
    string? Title,
    string? Code,
    DateTimeOffset? BirthDate,
    string? NationalId,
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
