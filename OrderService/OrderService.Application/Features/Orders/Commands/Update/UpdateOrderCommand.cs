using MediatR;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Domain.Entities;

namespace OrderService.Application.Features.Orders.Commands.Update;

public sealed record UpdateOrderCommand(
    string Id,
    string? AddressId = null,
    DeliveryMethod? DeliveryMethod = null,
    PaymentMethod? PaymentMethod = null,
    OrderStatus? Status = null,
    decimal? TotalAmount = null) : IRequest<OrderDto>;

