using CustomerService.Application.Features.RealCustomers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Queries.GetById;

public sealed record GetRealCustomerByIdQuery(Guid Id) : IRequest<RealCustomerDto?>;
