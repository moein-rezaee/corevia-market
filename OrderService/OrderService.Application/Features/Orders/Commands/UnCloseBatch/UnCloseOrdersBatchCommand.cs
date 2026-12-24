using MediatR;

namespace OrderService.Application.Features.Orders.Commands.UnCloseBatch;

public sealed record UnCloseOrdersBatchCommand(IReadOnlyCollection<Guid> Ids) : IRequest<Unit>;

