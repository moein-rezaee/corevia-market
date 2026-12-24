namespace CatalogService.Infrastructure.SepidarDB.Models;

internal sealed class InventoryReceiptItemEntity
{
	public int InventoryReceiptItemId { get; set; }
	public int InventoryReceiptRef { get; set; }
	public bool IsReturn { get; set; }
	public int ItemRef { get; set; }
	public decimal Quantity { get; set; }
	public InventoryReceiptEntity? InventoryReceipt { get; set; }
}
