using OrderService.Application.Features.Orders.Commands.Update;
using OrderService.Domain.Entities;

namespace OrderService.Api.Contracts.Orders;

public sealed class UpdateOrderRequest
{
    public string? AddressId { get; init; }
    public DeliveryMethod? DeliveryMethod { get; init; }
    public PaymentMethod? PaymentMethod { get; init; }
    public OrderStatus? Status { get; init; }
    public decimal? TotalAmount { get; init; }

    public UpdateOrderCommand ToCommand(string id)
        => new(
            id,
            AddressId,
            DeliveryMethod,
            PaymentMethod,
            Status,
            TotalAmount);
}

