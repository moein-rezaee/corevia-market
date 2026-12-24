using OrderService.Domain.Entities;

namespace OrderService.Application.Features.Orders.Dtos;

public sealed record OrderDto(
    string Id,
    int? Number,
    DateTime? Date,
    bool Closed,
    string? CurrencyId,
    string? CustomerId,
    string? AddressId,
    string? SaleTypeId,
    DeliveryMethod? DeliveryMethod,
    PaymentMethod? PaymentMethod,
    double? DiscountOnCustomer,
    double? Price,
    double? Discount,
    double? Tax,
    double? Duty,
    double? Addition,
    double? NetPrice,
    string? Description,
    DateTime? ExpirationDate,
    IReadOnlyCollection<OrderItemDto> Items,
    string? ProviderOrderId = null,
    string? SepidarSyncStatus = null,
    string? SepidarSyncError = null);

public sealed record OrderItemDto(
    string Id,
    string? ItemId,
    string? ItemTitle,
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
    double NetPrice);
