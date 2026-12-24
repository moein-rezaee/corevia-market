using MediatR;

namespace CustomerService.Application.Features.RealCustomers.Commands.Delete;

public sealed record DeleteRealCustomerCommand(Guid Id) : IRequest<Unit>;
