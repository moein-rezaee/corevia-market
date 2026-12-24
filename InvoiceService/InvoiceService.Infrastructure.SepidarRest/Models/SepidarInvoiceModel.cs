using System.Text.Json.Serialization;

namespace InvoiceService.Infrastructure.Sepidar.Models;

internal sealed class SepidarInvoiceModel
{
    [JsonPropertyName("InvoiceId")] public int? InvoiceId { get; set; }
    [JsonPropertyName("GUID")] public string? Guid { get; set; }
    [JsonPropertyName("OrderRef")] public int? OrderRef { get; set; }
    [JsonPropertyName("QuotationRef")] public int? QuotationRef { get; set; }
    [JsonPropertyName("Number")] public int? Number { get; set; }
    [JsonPropertyName("Description")] public string? Description { get; set; }
    [JsonPropertyName("Date")] public DateTime? Date { get; set; }
    [JsonPropertyName("CustomerRef")] public int? CustomerRef { get; set; }
    [JsonPropertyName("CurrencyRef")] public int? CurrencyRef { get; set; }
    [JsonPropertyName("Rate")] public double? Rate { get; set; }
    [JsonPropertyName("SaleTypeRef")] public int? SaleTypeRef { get; set; }
    [JsonPropertyName("AddressRef")] public int? AddressRef { get; set; }
    [JsonPropertyName("Price")] public double? Price { get; set; }
    [JsonPropertyName("Tax")] public double? Tax { get; set; }
    [JsonPropertyName("Duty")] public double? Duty { get; set; }
    [JsonPropertyName("Discount")] public double? Discount { get; set; }
    [JsonPropertyName("Addition")] public double? Addition { get; set; }
    [JsonPropertyName("NetPrice")] public double? NetPrice { get; set; }
    [JsonPropertyName("InvoiceItems")] public List<SepidarInvoiceItemModel>? InvoiceItems { get; set; }
}
