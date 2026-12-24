using CustomerService.Application.Features.Customers.Mappers;
using CustomerService.Application.Features.RealCustomers.Dtos;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.RealCustomers.Mappers;

public static class RealCustomerMapper
{
    public static RealCustomerDto ToDto(Customer customer)
    {
        var baseDto = CustomerMapper.ToDto(customer);
        return new RealCustomerDto(
            baseDto.Id,
            baseDto.FirstName,
            baseDto.LastName,
            baseDto.Title,
            baseDto.Code,
            baseDto.BirthDate,
            baseDto.NationalId,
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
