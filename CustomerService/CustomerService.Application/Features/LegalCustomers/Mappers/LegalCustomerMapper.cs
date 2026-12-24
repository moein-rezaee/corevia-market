using CustomerService.Application.Features.Customers.Mappers;
using CustomerService.Application.Features.LegalCustomers.Dtos;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.LegalCustomers.Mappers;

public static class LegalCustomerMapper
{
    public static LegalCustomerDto ToDto(Customer customer)
    {
        var baseDto = CustomerMapper.ToDto(customer);

        return new LegalCustomerDto(
            baseDto.Id,
            baseDto.Title ?? string.Empty,
            baseDto.CompanyName,
            baseDto.Code,
            baseDto.EconomicCode,
            baseDto.Email,
            baseDto.DiscountRate,
            baseDto.AccountingRemainder,
            baseDto.RemainderWithoutCheque,
            baseDto.QuantityCreditRemainder,
            baseDto.CreditRemainder,
            baseDto.Version,
            baseDto.Category,
            baseDto.Addresses,
            baseDto.Phones);
    }
}
