using MediatR;

namespace OrderService.Application.Features.Orders.Commands.CloseBatch;

public sealed record CloseOrdersBatchCommand(IReadOnlyCollection<Guid> Ids) : IRequest<Unit>;

