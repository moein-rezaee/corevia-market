using ErrorHandling.Core.Exceptions;
using MediatR;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using EventBus.Abstractions;
using Microsoft.Extensions.Logging;

namespace OrderService.Application.Features.Orders.Commands.Update;

public sealed class UpdateOrderCommandHandler(IOrderRepository repository,
IEventBus eventBus, ILogger<UpdateOrderCommandHandler> logger)
: IRequestHandler<UpdateOrderCommand, OrderDto>
{
    private readonly IOrderRepository _repository = repository;
    private readonly IEventBus _eventBus = eventBus;
    private readonly ILogger<UpdateOrderCommandHandler> _logger = logger;

    public async Task<OrderDto> Handle(UpdateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"سفارش با شناسه '{request.Id}' یافت نشد");

        var updatedFields = new List<string>();

        // آپدیت فیلدهایی که ارسال شده‌اند
        if (!string.IsNullOrEmpty(request.AddressId))
        {
            order.AddressId = request.AddressId;
            updatedFields.Add(nameof(Order.AddressId));
        }

        if (request.DeliveryMethod.HasValue)
        {
            order.DeliveryMethod = request.DeliveryMethod.Value;
            updatedFields.Add(nameof(Order.DeliveryMethod));
        }

        if (request.PaymentMethod.HasValue)
        {
            order.PaymentMethod = request.PaymentMethod.Value;
            updatedFields.Add(nameof(Order.PaymentMethod));
        }

        if (request.Status.HasValue)
        {
            order.Status = request.Status.Value;
            updatedFields.Add(nameof(Order.Status));
        }

        if (request.TotalAmount.HasValue)
        {
            order.NetPrice = (double)request.TotalAmount.Value;
            updatedFields.Add(nameof(Order.NetPrice));
        }

        await _repository.UpdateAsync(order, cancellationToken);

        return Map(order);
    }

    private static OrderDto Map(Order order)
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
