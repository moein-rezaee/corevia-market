using MediatR;
using OrderService.Application.Features.Orders.Dtos;

namespace OrderService.Application.Features.Orders.Commands.CreateWalletTopUp;

public sealed record CreateWalletTopUpOrderCommand(
    Guid TopUpIntentId,
    string UserId,
    string? PhoneNumber,
    decimal Amount) : IRequest<OrderDto>;
