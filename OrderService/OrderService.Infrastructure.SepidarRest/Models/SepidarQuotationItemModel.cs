using System.Text.Json.Serialization;

namespace OrderService.Infrastructure.Sepidar.Models;

internal sealed class SepidarQuotationItemModel
{
    [JsonPropertyName("QuotationItemID")] public int? QuotationItemID { get; set; }
    [JsonPropertyName("RowID")] public int? RowID { get; set; }
    [JsonPropertyName("ItemRef")] public int? ItemRef { get; set; }
    [JsonPropertyName("ItemTitle")] public string? ItemTitle { get; set; }
    [JsonPropertyName("TracingRef")] public int? TracingRef { get; set; }
    [JsonPropertyName("StockRef")] public int? StockRef { get; set; }
    [JsonPropertyName("Quantity")] public double? Quantity { get; set; }
    [JsonPropertyName("SecondaryQuantity")] public double? SecondaryQuantity { get; set; }
    [JsonPropertyName("Fee")] public double? Fee { get; set; }
    [JsonPropertyName("Price")] public double? Price { get; set; }
    [JsonPropertyName("Description")] public string? Description { get; set; }
    [JsonPropertyName("PriceInfoPercentDiscount")] public double? PriceInfoPercentDiscount { get; set; }
    [JsonPropertyName("PriceInfoPriceDiscount")] public double? PriceInfoPriceDiscount { get; set; }
    [JsonPropertyName("PriceInfoDiscountRate")] public double? PriceInfoDiscountRate { get; set; }
    [JsonPropertyName("AggregateAmountPercentDiscount")] public double? AggregateAmountPercentDiscount { get; set; }
    [JsonPropertyName("AggregateAmountPriceDiscount")] public double? AggregateAmountPriceDiscount { get; set; }
    [JsonPropertyName("AggregateAmountDiscountRate")] public double? AggregateAmountDiscountRate { get; set; }
    [JsonPropertyName("IsAggregateDiscountInvoiceItem")] public bool? IsAggregateDiscountInvoiceItem { get; set; }
    [JsonPropertyName("CustomerDiscount")] public double? CustomerDiscount { get; set; }
    [JsonPropertyName("CustomerDiscountRate")] public double? CustomerDiscountRate { get; set; }
    [JsonPropertyName("Discount")] public double? Discount { get; set; }
    [JsonPropertyName("DiscountParentRef")] public int? DiscountParentRef { get; set; }
    [JsonPropertyName("Tax")] public double? Tax { get; set; }
    [JsonPropertyName("Duty")] public double? Duty { get; set; }
    [JsonPropertyName("Addition")] public double? Addition { get; set; }
    [JsonPropertyName("NetPrice")] public double? NetPrice { get; set; }
}

