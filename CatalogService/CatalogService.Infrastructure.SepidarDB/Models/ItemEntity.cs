namespace CatalogService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for INV.Item table
/// </summary>
internal sealed class ItemEntity
{
	public int ItemId { get; set; }
	public int Type { get; set; }
	public string Code { get; set; } = string.Empty;
	public string Title { get; set; } = string.Empty;
	public string? TitleEn { get; set; }
	public string? BarCode { get; set; }
	public int? UnitRef { get; set; }
	public int? SecondaryUnitRef { get; set; }
	public bool IsUnitRatioConstant { get; set; }
	public double? UnitsRatio { get; set; }
	public double? MinimumAmount { get; set; }
	public double? MaximumAmount { get; set; }
	public bool CanHaveTracing { get; set; }
	public int? TracingCategoryRef { get; set; }
	public bool IsPricingBasedOnTracing { get; set; }
	public bool TaxExempt { get; set; }
	public bool TaxExemptPurchase { get; set; }
	public bool Sellable { get; set; } = true;
	public int? DefaultStockRef { get; set; }
	public int? PurchaseGroupRef { get; set; }
	public int? SaleGroupRef { get; set; }
	public int? CompoundBarcodeRef { get; set; }
	public int? ItemCategoryRef { get; set; }
	public bool IsActive { get; set; }
	public int? AccountSLRef { get; set; }
	public decimal TaxRate { get; set; }
	public decimal DutyRate { get; set; }
	public int? CodingGroupRef { get; set; }
	public bool SerialTracking { get; set; }
	public decimal? Weight { get; set; }
	public decimal? Volume { get; set; }
	public string? IranCode { get; set; }
	public int Version { get; set; }

	// Navigation properties
	public UnitEntity? PrimaryUnit { get; set; }
	public UnitEntity? SecondaryUnit { get; set; }
	public GroupingEntity? SaleGroup { get; set; }
	public GroupingEntity? CodingGroup { get; set; }
	public GroupingEntity? PurchaseGroup { get; set; }
}
