namespace InvoiceService.Domain.Clients;

/// <summary>
/// Order DTO دریافتی از OrderService
/// </summary>
public sealed class OrderDto
{
    public string Id { get; set; } = string.Empty;
    public int Number { get; set; }
    public DateTimeOffset Date { get; set; }
    public bool Closed { get; set; }
    public string? CurrencyId { get; set; }
    public string? CustomerId { get; set; }
    public string? AddressId { get; set; }
    public string? SaleTypeId { get; set; }
    public int? DeliveryMethod { get; set; }
    public int? PaymentMethod { get; set; }
    public double DiscountOnCustomer { get; set; }
    public double Price { get; set; }
    public double Discount { get; set; }
    public double? Tax { get; set; }
    public double? Duty { get; set; }
    public double? Addition { get; set; }
    public double NetPrice { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset? ExpirationDate { get; set; }
    public OrderItemDto[] Items { get; set; } = Array.Empty<OrderItemDto>();
}

public sealed class OrderItemDto
{
    public string Id { get; set; } = string.Empty;
    public string ItemId { get; set; } = string.Empty;
    public string? ItemTitle { get; set; }
    public string? TracingId { get; set; }
    public string? StockId { get; set; }
    public double Quantity { get; set; }
    public double? SecondaryQuantity { get; set; }
    public double Fee { get; set; }
    public double Price { get; set; }
    public double Discount { get; set; }
    public double? Tax { get; set; }
    public double? Duty { get; set; }
    public double? Addition { get; set; }
    public double NetPrice { get; set; }
}
