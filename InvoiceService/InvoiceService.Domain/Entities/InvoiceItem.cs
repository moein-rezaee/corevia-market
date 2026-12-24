namespace InvoiceService.Domain.Entities;

public sealed class InvoiceItem
{
    public string Id { get; set; } = string.Empty;

    public string? ItemId { get; set; }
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
    public int? DiscountInvoiceItemRef { get; set; }
    public int? ProductPackRef { get; set; }
}
