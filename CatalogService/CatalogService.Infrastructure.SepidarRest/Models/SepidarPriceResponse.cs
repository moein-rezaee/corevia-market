namespace CatalogService.Infrastructure.Sepidar.Models;

internal sealed class SepidarPriceResponse
{
    public int PriceNoteItemID { get; set; }
    public int SaleTypeRef { get; set; }
    public int ItemRef { get; set; }
    public int? TracingRef { get; set; }
    public int CurrencyRef { get; set; }
    public int UnitRef { get; set; }
    public decimal Fee { get; set; }
    public int? CustomerGroupingRef { get; set; }
    public bool CanChangeInvoiceFee { get; set; }
    public bool CanChangeInvoiceDiscount { get; set; }
    public decimal? UpperMargin { get; set; }
    public decimal? LowerMargin { get; set; }
    public decimal AdditionRate { get; set; }
}
