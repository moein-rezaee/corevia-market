using MediatR;

namespace CustomerService.Application.Features.LegalCustomers.Commands.Delete;

public sealed record DeleteLegalCustomerCommand(Guid Id) : IRequest<Unit>;
