using System.Text.Json.Serialization;

namespace OrderService.Infrastructure.Sepidar.Models;

internal sealed class SepidarQuotationModel
{
    [JsonPropertyName("ID")] public int Id { get; set; }
    [JsonPropertyName("GUID")] public string? Guid { get; set; }
    [JsonPropertyName("Number")] public int? Number { get; set; }
    [JsonPropertyName("Date")] public DateTime? Date { get; set; }
    [JsonPropertyName("Closed")] public bool? Closed { get; set; }
    [JsonPropertyName("CurrencyRef")] public int? CurrencyRef { get; set; }
    [JsonPropertyName("CustomerRef")] public int? CustomerRef { get; set; }
    [JsonPropertyName("AddressRef")] public int? AddressRef { get; set; }
    [JsonPropertyName("SaleTypeRef")] public int? SaleTypeRef { get; set; }
    [JsonPropertyName("DiscountOnCustomer")] public double? DiscountOnCustomer { get; set; }
    [JsonPropertyName("Price")] public double? Price { get; set; }
    [JsonPropertyName("Discount")] public double? Discount { get; set; }
    [JsonPropertyName("Tax")] public double? Tax { get; set; }
    [JsonPropertyName("Duty")] public double? Duty { get; set; }
    [JsonPropertyName("Addition")] public double? Addition { get; set; }
    [JsonPropertyName("NetPrice")] public double? NetPrice { get; set; }
    [JsonPropertyName("Description")] public string? Description { get; set; }
    [JsonPropertyName("ExpirationDate")] public DateTime? ExpirationDate { get; set; }
    [JsonPropertyName("Items")] public List<SepidarQuotationItemModel>? Items { get; set; }
}

