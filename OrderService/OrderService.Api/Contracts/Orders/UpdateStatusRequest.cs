using OrderService.Domain.Entities;

namespace OrderService.Api.Contracts.Orders;

public sealed class UpdateStatusRequest
{
    public OrderStatus Status { get; init; }
}
