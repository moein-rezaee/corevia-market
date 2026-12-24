using System.Collections.Generic;

namespace CatalogService.Infrastructure.Sepidar.Models;

internal sealed class SepidarItemResponse
{
    public int ItemID { get; set; }
    public string? Code { get; set; }
    public string? Barcode { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsSellable { get; set; }
    public int Type { get; set; }
    public int? UnitRef { get; set; }
    public int? SecondaryUnitRef { get; set; }
    public decimal? UnitsRatio { get; set; }
    public bool IsUnitRatioConstant { get; set; }
    public decimal? Weight { get; set; }
    public decimal? Volume { get; set; }
    public decimal? ConsumerFee { get; set; }
    public decimal TotalInventory { get; set; }
    public bool IsTaxExempt { get; set; }
    public decimal? TaxRate { get; set; }
    public decimal? DutyRate { get; set; }
    public bool BrokerSellable { get; set; }
    public int? SaleGroupRef { get; set; }
    public int? CodingGroupRef { get; set; }
    public int? PurchaseGroupRef { get; set; }
    public IReadOnlyCollection<object>? PropertyValues { get; set; }
}
