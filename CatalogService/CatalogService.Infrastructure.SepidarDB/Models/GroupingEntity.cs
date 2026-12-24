namespace CatalogService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for GNR.Grouping table
/// </summary>
internal sealed class GroupingEntity
{
	public int GroupingId { get; set; }
	public string EntityType { get; set; } = string.Empty;
	public string Code { get; set; } = string.Empty;
	public string FullCode { get; set; } = string.Empty;
	public string Title { get; set; } = string.Empty;
	public string? TitleEn { get; set; }
	public decimal? MaximumCredit { get; set; }
	public bool HasCredit { get; set; }
	public int CreditCheckingType { get; set; } = 3;
	public int Version { get; set; }
	public int? CalculationFormulaRef { get; set; }
	public int? ParentGroupRef { get; set; }

	// Navigation properties
	public ICollection<ItemEntity> SaleGroupItems { get; set; } = new List<ItemEntity>();
	public ICollection<ItemEntity> CodingGroupItems { get; set; } = new List<ItemEntity>();
	public ICollection<ItemEntity> PurchaseGroupItems { get; set; } = new List<ItemEntity>();
}
