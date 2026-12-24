using CustomerService.Application.Features.Addresses.Dtos;
using CustomerService.Application.Features.Customers.Dtos;

namespace CustomerService.Application.Features.Profiles.Dtos;

public sealed record SignupProfileDto(CustomerDto Customer, AddressDto Address);
