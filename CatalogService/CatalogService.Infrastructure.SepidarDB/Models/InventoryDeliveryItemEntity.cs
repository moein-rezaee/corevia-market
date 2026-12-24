namespace CatalogService.Infrastructure.SepidarDB.Models;

internal sealed class InventoryDeliveryItemEntity
{
	public int InventoryDeliveryItemId { get; set; }
	public int InventoryDeliveryRef { get; set; }
	public bool IsReturn { get; set; }
	public int ItemRef { get; set; }
	public decimal Quantity { get; set; }
	public InventoryDeliveryEntity? InventoryDelivery { get; set; }
}
