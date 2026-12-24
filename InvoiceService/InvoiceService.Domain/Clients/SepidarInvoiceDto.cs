namespace InvoiceService.Domain.Clients;

/// <summary>
/// Request DTO برای ثبت Invoice در SepidarGateway
/// </summary>
public sealed class SepidarInvoiceRequestDto
{
    public string GUID { get; set; } = string.Empty;
    public int? CurrencyRef { get; set; }
    public int? CustomerRef { get; set; }
    public int? AddressRef { get; set; }
    public int? SaleTypeRef { get; set; }
    public double DiscountOnCustomer { get; set; }
    public double Price { get; set; }
    public double Discount { get; set; }
    public double Tax { get; set; }
    public double Duty { get; set; }
    public double Addition { get; set; }
    public SepidarInvoiceItemDto[] Items { get; set; } = Array.Empty<SepidarInvoiceItemDto>();
}

public sealed class SepidarInvoiceItemDto
{
    public int? ItemRef { get; set; }
    public double Quantity { get; set; }
    public double UnitPrice { get; set; }
    public double Discount { get; set; }
}

/// <summary>
/// Response DTO از SepidarGateway بعد از ثبت Invoice
/// </summary>
public sealed class SepidarInvoiceResponseDto
{
    public int InvoiceID { get; set; }
    public int? OrderRef { get; set; }
    public int? QuotationRef { get; set; }
    public int Number { get; set; }
    public DateTimeOffset Date { get; set; }
    public int? CustomerRef { get; set; }
    public int? CurrencyRef { get; set; }
    public double Rate { get; set; }
    public int? SaleTypeRef { get; set; }
    public int? AddressRef { get; set; }
    public double Price { get; set; }
    public double Tax { get; set; }
    public double Duty { get; set; }
    public double Discount { get; set; }
    public double Addition { get; set; }
    public double NetPrice { get; set; }
}
