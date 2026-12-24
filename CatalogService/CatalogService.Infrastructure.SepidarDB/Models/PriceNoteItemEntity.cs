namespace CatalogService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for SLS.PriceNoteItem table
/// </summary>
internal sealed class PriceNoteItemEntity
{
	public int PriceNoteItemId { get; set; }
	public int PriceNoteRef { get; set; }
	public int SaleTypeRef { get; set; }
	public int ItemRef { get; set; }
	public int UnitRef { get; set; }
	public decimal Fee { get; set; }
	public int? CurrencyRef { get; set; }
	public decimal? Discount { get; set; }
	public bool CanChangeInvoiceFee { get; set; }
	public bool CanChangeInvoiceDiscount { get; set; }
	public decimal AdditionRate { get; set; }
	public int? TracingRef { get; set; }
	public int? CustomerGroupingRef { get; set; }
	public decimal? LowerMargin { get; set; }
	public decimal? UpperMargin { get; set; }

	// Navigation properties
	public PriceNoteEntity? PriceNote { get; set; }
	public SaleTypeEntity? SaleType { get; set; }
	public ItemEntity? Item { get; set; }
	public UnitEntity? Unit { get; set; }
	public CurrencyEntity? Currency { get; set; }
	public GroupingEntity? CustomerGrouping { get; set; }
}
