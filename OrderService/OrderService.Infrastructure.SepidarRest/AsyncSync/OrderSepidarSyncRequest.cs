using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.SepidarRest.AsyncSync;

internal sealed record OrderSepidarSyncRequest(
    string LocalOrderId,
    Guid? BusinessReferenceId,
    string? CustomerId,
    string? CurrencyId,
    string? SaleTypeId,
    string? StockId,
    string? AddressId,
    DeliveryMethod? DeliveryMethod,
    PaymentMethod? PaymentMethod,
    double TotalAmount,
    IReadOnlyCollection<OrderItem> Items,
    int Attempt = 1);

