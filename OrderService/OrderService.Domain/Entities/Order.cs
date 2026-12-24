namespace OrderService.Domain.Entities;

public sealed class Order
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public int? Number { get; set; }
    public DateTime? Date { get; set; }
    public bool Closed { get; set; }
    public string? CurrencyId { get; set; }
    public string? CustomerId { get; set; }
    public string? AddressId { get; set; }
    public string? SaleTypeId { get; set; }
    public DeliveryMethod? DeliveryMethod { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public double? DiscountOnCustomer { get; set; }
    public double? Price { get; set; }
    public double? Discount { get; set; }
    public double? Tax { get; set; }
    public double? Duty { get; set; }
    public double? Addition { get; set; }
    public double? NetPrice { get; set; }
    public string? Description { get; set; }
    public DateTime? ExpirationDate { get; set; }
    public string? ProviderOrderId { get; set; }
    public string? SepidarSyncStatus { get; set; }
    public string? SepidarSyncError { get; set; }
    public IReadOnlyCollection<OrderItem> Items { get; set; } = Array.Empty<OrderItem>();
}
