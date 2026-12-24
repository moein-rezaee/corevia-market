using System.Text.Json.Serialization;

namespace InvoiceService.Infrastructure.Sepidar.Models;

internal sealed class SepidarInvoiceItemModel
{
    [JsonPropertyName("InvoiceItemID")] public int? InvoiceItemID { get; set; }
    [JsonPropertyName("RowID")] public int? RowID { get; set; }
    [JsonPropertyName("ItemRef")] public int? ItemRef { get; set; }
    [JsonPropertyName("ItemTitle")] public string? ItemTitle { get; set; }
    [JsonPropertyName("TracingRef")] public int? TracingRef { get; set; }
    [JsonPropertyName("StockRef")] public int? StockRef { get; set; }
    [JsonPropertyName("Quantity")] public double? Quantity { get; set; }
    [JsonPropertyName("SecondaryQuantity")] public double? SecondaryQuantity { get; set; }
    [JsonPropertyName("Fee")] public double? Fee { get; set; }
    [JsonPropertyName("Price")] public double? Price { get; set; }
    [JsonPropertyName("Discount")] public double? Discount { get; set; }
    [JsonPropertyName("Tax")] public double? Tax { get; set; }
    [JsonPropertyName("Duty")] public double? Duty { get; set; }
    [JsonPropertyName("Addition")] public double? Addition { get; set; }
    [JsonPropertyName("NetPrice")] public double? NetPrice { get; set; }
    [JsonPropertyName("DiscountInvoiceItemRef")] public int? DiscountInvoiceItemRef { get; set; }
    [JsonPropertyName("ProductPackRef")] public int? ProductPackRef { get; set; }
}
