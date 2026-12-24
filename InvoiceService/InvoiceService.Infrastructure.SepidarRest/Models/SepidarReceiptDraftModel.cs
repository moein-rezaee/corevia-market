using System.Text.Json.Serialization;

namespace InvoiceService.Infrastructure.Sepidar.Models;

internal sealed class SepidarReceiptDraftModel
{
    [JsonPropertyName("Date")] public DateTime Date { get; set; }
    [JsonPropertyName("Description")] public string? Description { get; set; }
    [JsonPropertyName("Number")] public string Number { get; set; } = string.Empty;
    [JsonPropertyName("BankAccountID")] public int BankAccountID { get; set; }
    [JsonPropertyName("Amount")] public decimal Amount { get; set; }
}
