using MediatR;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Domain.Ports;

namespace OrderService.Application.Features.Orders.Queries.GetById;

public sealed class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDto?>
{
    private readonly IOrderQueryRepository _repository;

    public GetOrderByIdQueryHandler(IOrderQueryRepository repository)
    {
        _repository = repository;
    }

    public async Task<OrderDto?> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return order is null
            ? null
            : Map(order);
    }

    private static OrderDto Map(Domain.Entities.Order order)
        => new(
            order.Id,
            order.Number,
            order.Date,
            order.Closed,
            order.CurrencyId,
            order.CustomerId,
            order.AddressId,
            order.SaleTypeId,
            order.DeliveryMethod,
            order.PaymentMethod,
            order.DiscountOnCustomer,
            order.Price,
            order.Discount,
            order.Tax,
            order.Duty,
            order.Addition,
            order.NetPrice,
            order.Description,
            order.ExpirationDate,
            order.Items.Select(i => new OrderItemDto(
                i.Id,
                i.ItemId,
                i.ItemTitle,
                i.TracingId,
                i.StockId,
                i.SaleTypeId,
                i.UnitId,
                i.Quantity,
                i.SecondaryQuantity,
                i.Fee,
                i.Price,
                i.Discount,
                i.Tax,
                i.Duty,
                i.Addition,
                i.NetPrice)).ToArray(),
            order.ProviderOrderId,
            order.SepidarSyncStatus,
            order.SepidarSyncError);
}
