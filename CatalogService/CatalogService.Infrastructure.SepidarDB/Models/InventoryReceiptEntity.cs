namespace CatalogService.Infrastructure.SepidarDB.Models;

internal sealed class InventoryReceiptEntity
{
	public int InventoryReceiptId { get; set; }
	public bool IsReturn { get; set; }
	public int StockRef { get; set; }
	public DateTime Date { get; set; }
	public int FiscalYearRef { get; set; }
}
