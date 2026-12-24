namespace CatalogService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for INV.ItemStockSummary table.
/// </summary>
internal sealed class ItemStockSummaryEntity
{
	public int ItemStockSummaryId { get; set; }
	public int ItemRef { get; set; }
	public int StockRef { get; set; }
	public decimal Quantity { get; set; }
	public int Version { get; set; }
}
