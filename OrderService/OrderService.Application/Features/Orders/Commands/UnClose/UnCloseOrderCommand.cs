using MediatR;

namespace OrderService.Application.Features.Orders.Commands.UnClose;

public sealed record UnCloseOrderCommand(string Id) : IRequest<Unit>;

