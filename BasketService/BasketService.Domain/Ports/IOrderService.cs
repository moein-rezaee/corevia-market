namespace BasketService.Domain.Ports;

/// <summary>
/// Port for communicating with OrderService to create orders.
/// </summary>
public interface IOrderService
{
    /// <summary>
    /// Creates an order from the basket.
    /// </summary>
    Task<CreateOrderResult> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken);
}

public sealed record CreateOrderRequest(
    string UserId,
    Guid BasketId,
    string? CustomerId,
    string? CurrencyId,
    string? SaleTypeId,
    string? AddressId,
    int DeliveryMethod,
    int PaymentMethod,
    decimal TotalAmount,
    IReadOnlyCollection<CreateOrderItemRequest> Items);

public sealed record CreateOrderItemRequest(
    string ItemId,
    string? TracingId,
    string? StockId,
    double Quantity,
    double? SecondaryQuantity,
    double Fee,
    double Price,
    double Discount,
    double? Tax,
    double? Duty,
    double? Addition,
    double NetPrice);

public sealed record CreateOrderResult(
    string OrderId,
    string? OrderNumber,
    bool Success,
    string? ErrorMessage,
    string? ErrorCode = null,
    int? StatusCode = null);
