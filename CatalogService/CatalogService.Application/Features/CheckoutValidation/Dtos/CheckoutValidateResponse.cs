namespace CatalogService.Application.Features.CheckoutValidation.Dtos;

public sealed class CheckoutValidateResponse
{
    public bool IsValid { get; set; }
    public List<CheckoutValidateItemResult> Items { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

public sealed class CheckoutValidateItemResult
{
    public Guid ItemId { get; set; }
    public string? StockId { get; set; }
    public int RequestedQty { get; set; }
    public int AvailableQty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalPrice { get; set; }
    public bool IsAvailable { get; set; }
    public string? CurrencyId { get; set; }
}
