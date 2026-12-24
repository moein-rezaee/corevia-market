using System.Text.Json.Serialization;

namespace CustomerService.Infrastructure.Sepidar.Models;

internal sealed class SepidarCustomerUpdateRequest
{
    [JsonPropertyName("GUID")]
    public string? Guid { get; set; }

    [JsonPropertyName("Name")]
    public string? FirstName { get; set; }

    [JsonPropertyName("LastName")]
    public string? LastName { get; set; }

    [JsonPropertyName("CustomerType")]
    public int? CustomerType { get; set; }

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }

    [JsonPropertyName("BirthDate")]
    public DateTimeOffset? BirthDate { get; set; }

    [JsonPropertyName("NationalID")]
    public string? NationalId { get; set; }

    [JsonPropertyName("EconomicCode")]
    public string? EconomicCode { get; set; }

    [JsonPropertyName("Version")]
    public int? Version { get; set; }

    [JsonPropertyName("Addresses")]
    public List<SepidarCustomerAddressRequest> Addresses { get; set; } = new();
}
