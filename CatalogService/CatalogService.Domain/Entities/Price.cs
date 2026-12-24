namespace CatalogService.Domain.Entities;

public sealed record Price
{
    public string Id { get; init; } = string.Empty;
    public string SaleTypeId { get; init; } = string.Empty;
    public string ItemId { get; init; } = string.Empty;
    public string? TracingId { get; init; }
    public string CurrencyId { get; init; } = string.Empty;
    public string UnitId { get; init; } = string.Empty;
    public decimal Fee { get; init; }
    public string? CustomerCategoryId { get; init; }
    public bool CanChangeInvoiceFee { get; init; }
    public bool CanChangeInvoiceDiscount { get; init; }
    public decimal? UpperMargin { get; init; }
    public decimal? LowerMargin { get; init; }
    public decimal AdditionRate { get; init; }
}
