using MediatR;

namespace CustomerService.Application.Features.Addresses.Commands.Delete;

public sealed record DeleteAddressCommand(Guid Id) : IRequest<Unit>;
