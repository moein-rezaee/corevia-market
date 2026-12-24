namespace InvoiceService.Domain.Entities;

public sealed class Invoice
{
    public string Id { get; set; } = string.Empty;
    public int? Number { get; set; }
    public string? Description { get; set; }
    public DateTime? Date { get; set; }
    public string? QuotationId { get; set; }
    public string? OrderId { get; set; }
    public string? CustomerId { get; set; }
    public string? CurrencyId { get; set; }
    public double? Rate { get; set; }
    public string? SaleTypeId { get; set; }
    public string? AddressId { get; set; }
    public double? Price { get; set; }
    public double? Tax { get; set; }
    public double? Duty { get; set; }
    public double? Discount { get; set; }
    public double? Addition { get; set; }
    public double? NetPrice { get; set; }
    public bool IsPaid { get; set; }
    public int StatusCode { get; set; }
    public IReadOnlyCollection<InvoiceItem> Items { get; set; } = Array.Empty<InvoiceItem>();
}
