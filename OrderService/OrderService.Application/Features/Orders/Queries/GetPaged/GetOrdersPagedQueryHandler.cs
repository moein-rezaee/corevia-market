using MediatR;
using OrderService.Application.Common.Pagination;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Domain.Ports;

namespace OrderService.Application.Features.Orders.Queries.GetPaged;

public sealed class GetOrdersPagedQueryHandler : IRequestHandler<GetOrdersPagedQuery, PagedResponse<OrderDto>>
{
    private readonly IOrderQueryRepository _repository;

    public GetOrdersPagedQueryHandler(IOrderQueryRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<OrderDto>> Handle(GetOrdersPagedQuery request, CancellationToken cancellationToken)
    {
        if (request.ForceRefresh)
        {
            await _repository.RefreshAsync(cancellationToken).ConfigureAwait(false);
        }

        var (items, total) = await _repository
            .GetPagedAsync(request.CustomerId, request.Status, request.PageNumber, request.PageSize, cancellationToken)
            .ConfigureAwait(false);

        var mapped = items.Select(Map).ToArray();
        return new PagedResponse<OrderDto>(mapped, request.PageNumber, request.PageSize, total);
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
