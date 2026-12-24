namespace CatalogService.Infrastructure.SepidarDB.Models;

internal sealed class InventoryDeliveryEntity
{
	public int InventoryDeliveryId { get; set; }
	public bool IsReturn { get; set; }
	public int StockRef { get; set; }
	public DateTime Date { get; set; }
	public int FiscalYearRef { get; set; }
}
