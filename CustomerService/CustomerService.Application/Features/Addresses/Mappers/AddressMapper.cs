using CustomerService.Application.Features.Addresses.Dtos;
using CustomerService.Application.Features.Customers.Dtos;
using CustomerService.Application.Features.Customers.Mappers;
using CustomerService.Domain.Entities;

namespace CustomerService.Application.Features.Addresses.Mappers;

public static class AddressMapper
{
    public static AddressDto ToDto(CustomerAddress address)
    {
        var customerDto = CustomerMapper.ToDto(address);
        return new AddressDto(
            customerDto.Id,
            customerDto.CustomerId,
            customerDto.Title,
            customerDto.IsMain,
            customerDto.City,
            customerDto.Address,
            customerDto.PostalCode,
            customerDto.Description,
            customerDto.Latitude,
            customerDto.Longitude);
    }

    public static CustomerAddress ToDomain(AddressDto dto)
    {
        var customerDto = new CustomerAddressDto(
            dto.Id,
            dto.CustomerId,
            dto.Title,
            dto.IsMain,
            dto.City,
            dto.Address,
            dto.PostalCode,
            dto.Description,
            dto.Latitude,
            dto.Longitude);

        return CustomerMapper.ToDomain(customerDto);
    }
}
