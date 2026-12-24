using MediatR;

namespace OrderService.Application.Features.Orders.Commands.Batch;

public sealed record CreateOrdersBatchCommand() : IRequest<Unit>;

