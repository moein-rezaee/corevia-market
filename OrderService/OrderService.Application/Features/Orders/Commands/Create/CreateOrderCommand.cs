using MediatR;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Domain.Entities;

namespace OrderService.Application.Features.Orders.Commands.Create;

public sealed record CreateOrderCommand(
    string UserId,
    string? PhoneNumber,
    Guid? BasketId,
    string? CustomerId,
    string? CustomerPhone,
    string? CustomerEmail,
    string? CustomerFirstName,
    string? CustomerLastName,
    string? CustomerNationalId,
    string? CustomerCode,
    IReadOnlyList<string>? CustomerLookupFields,
    string? Description,
    string? BillingAddress,
    string? BillingCity,
    string? BillingState,
    string? BillingPostcode,
    string? StockId,
    string? CurrencyId,
    string? SaleTypeId,
    string? AddressId,
    DeliveryMethod? DeliveryMethod,
    PaymentMethod? PaymentMethod,
    decimal TotalAmount,
    IReadOnlyCollection<CreateOrderItemCommand> Items) : IRequest<OrderDto>;

public sealed record CreateOrderItemCommand(
    string ItemId,
    string? TracingId,
    string? StockId,
    string? SaleTypeId,
    string? UnitId,
    double Quantity,
    double? SecondaryQuantity,
    double Fee,
    double Price,
    double Discount,
    double? Tax,
    double? Duty,
    double? Addition,
    double NetPrice,
    string? ProductCode = null);
