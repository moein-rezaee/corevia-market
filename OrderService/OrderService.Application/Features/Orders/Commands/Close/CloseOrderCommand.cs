using MediatR;

namespace OrderService.Application.Features.Orders.Commands.Close;

public sealed record CloseOrderCommand(string Id) : IRequest<Unit>;

