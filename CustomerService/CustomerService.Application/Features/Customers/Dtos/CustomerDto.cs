using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Customers.Dtos;

public sealed record CustomerDto(
    Guid Id,
    string FirstName,
    string? LastName,
    string? CompanyName,
    CustomerType? CustomerType,
    string? Title,
    string? Code,
    DateTimeOffset? BirthDate,
    string? NationalId,
    string? EconomicCode,
    decimal? DiscountRate,
    decimal? AccountingRemainder,
    decimal? RemainderWithoutCheque,
    decimal? QuantityCreditRemainder,
    decimal? CreditRemainder,
    string? Email,
    int? Version,
    CustomerCategoryDto? Category,
    IReadOnlyCollection<CustomerAddressDto> Addresses,
    IReadOnlyCollection<CustomerPhoneDto> Phones);

public sealed record CustomerCategoryDto(
    Guid Id,
    string Title,
    long Code);
