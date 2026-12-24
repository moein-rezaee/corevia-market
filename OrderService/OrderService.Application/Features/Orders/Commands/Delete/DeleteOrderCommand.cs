using MediatR;

namespace OrderService.Application.Features.Orders.Commands.Delete;

public sealed record DeleteOrderCommand(string Id) : IRequest<Unit>;

