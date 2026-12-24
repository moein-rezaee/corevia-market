namespace CatalogService.Domain.Entities;

public sealed record Item
{
    public string Id { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string? Barcode { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool IsSellable { get; init; }
    public ItemType Type { get; init; }
    public string? PrimaryUnitId { get; init; }
    public string? SecondaryUnitId { get; init; }
    public decimal? UnitsRatio { get; init; }
    public bool IsUnitRatioConstant { get; init; }
    public decimal? Weight { get; init; }
    public decimal? Volume { get; init; }
    public decimal? ConsumerFee { get; init; }
    public decimal TotalInventory { get; init; }
    /// <summary>
    /// True when the configured authoritative stock source contains a numeric value
    /// for this item. Defaults to true for customers that use ledger-derived stock.
    /// </summary>
    public bool HasStockSourceValue { get; init; } = true;
    public bool IsTaxExempt { get; init; }
    public decimal? TaxRate { get; init; }
    public decimal? DutyRate { get; init; }
    public bool BrokerSellable { get; init; }
    public string? SaleGroupId { get; init; }
    public string? CodingGroupId { get; init; }
    public string? PurchaseGroupId { get; init; }
}
