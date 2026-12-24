using MediatR;

namespace CustomerService.Application.Features.Phones.Commands.Delete;

public sealed record DeletePhoneCommand(Guid Id) : IRequest<Unit>;
