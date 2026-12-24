using CustomerService.Application.Features.LegalCustomers.Dtos;
using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Queries.GetById;

public sealed record GetLegalCustomerByIdQuery(Guid Id) : IRequest<LegalCustomerDto?>;
