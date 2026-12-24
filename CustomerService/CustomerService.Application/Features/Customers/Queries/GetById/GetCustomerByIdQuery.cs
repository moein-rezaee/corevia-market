using CustomerService.Application.Features.Customers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.Customers.Queries.GetById;

public sealed record GetCustomerByIdQuery(Guid Id) : IRequest<CustomerDto?>;
