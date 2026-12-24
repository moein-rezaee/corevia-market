using System.Text.Json.Serialization;

namespace InvoiceService.Infrastructure.Sepidar.Models;

internal sealed class SepidarReceiptModel
{
    [JsonPropertyName("ReceiptID")] public int? ReceiptID { get; set; }
    [JsonPropertyName("Guid")] public string? Guid { get; set; }
    [JsonPropertyName("Date")] public DateTime Date { get; set; }
    [JsonPropertyName("Description")] public string? Description { get; set; }
    [JsonPropertyName("Discount")] public double Discount { get; set; }
    [JsonPropertyName("InvoiceID")] public int? InvoiceID { get; set; }
    [JsonPropertyName("CustomerRef")] public int? CustomerRef { get; set; }
    [JsonPropertyName("CurrencyRef")] public int? CurrencyRef { get; set; }
    [JsonPropertyName("Drafts")] public List<SepidarReceiptDraftModel>? Drafts { get; set; }
    [JsonPropertyName("Draft")] public List<SepidarReceiptDraftModel>? Draft { get; set; }
}
