using CustomerService.Application.Features.Customers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Customers.Queries.GetByPhone;

public sealed record GetCustomerByPhoneQuery(string PhoneNumber, bool Fresh = false) : IRequest<CustomerDto?>;
