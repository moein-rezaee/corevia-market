using System.Text.Json.Serialization;

namespace CustomerService.Infrastructure.Sepidar.Models;

internal sealed class SepidarCustomerModel
{
    [JsonPropertyName("CustomerID")]
    public int CustomerId { get; set; }

    [JsonPropertyName("GUID")]
    public string? Guid { get; set; }

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }

    [JsonPropertyName("CustomerType")]
    public int? CustomerType { get; set; }

    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("Code")]
    public string? Code { get; set; }

    [JsonPropertyName("Name")]
    public string FirstName { get; set; } = string.Empty;

    [JsonPropertyName("LastName")]
    public string? LastName { get; set; }

    [JsonPropertyName("BirthDate")]
    public DateTimeOffset? BirthDate { get; set; }

    [JsonPropertyName("NationalID")]
    public string? NationalId { get; set; }

    [JsonPropertyName("EconomicCode")]
    public string? EconomicCode { get; set; }

    [JsonPropertyName("GroupingRef")]
    public int? GroupingRef { get; set; }

    [JsonPropertyName("DiscountRate")]
    public decimal? DiscountRate { get; set; }

    [JsonPropertyName("AccountingRemainder")]
    public decimal? AccountingRemainder { get; set; }

    [JsonPropertyName("RemainderWithoutCheque")]
    public decimal? RemainderWithoutCheque { get; set; }

    [JsonPropertyName("QuantityCreditRemainder")]
    public decimal? QuantityCreditRemainder { get; set; }

    [JsonPropertyName("CreditRemainder")]
    public decimal? CreditRemainder { get; set; }

    [JsonPropertyName("Email")]
    public string? Email { get; set; }

    [JsonPropertyName("Version")]
    public int? Version { get; set; }

    [JsonPropertyName("Addresses")]
    public List<SepidarCustomerAddressModel> Addresses { get; set; } = new();
}
