using System.Text.Json.Serialization;

namespace CustomerService.Infrastructure.Sepidar.Models;

internal sealed class SepidarCustomerCreateRequest
{
    [JsonPropertyName("GUID")]
    public string Guid { get; set; } = System.Guid.NewGuid().ToString();

    [JsonPropertyName("PhoneNumber")]
    public string? PhoneNumber { get; set; }

    [JsonPropertyName("CustomerType")]
    public int? CustomerType { get; set; }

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

    [JsonPropertyName("Addresses")]
    public List<SepidarCustomerAddressRequest> Addresses { get; set; } = new();
}

internal sealed class SepidarCustomerAddressRequest
{
    [JsonPropertyName("GUID")]
    public string? Guid { get; set; }

    [JsonPropertyName("CustomerAddressID")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? CustomerAddressId { get; set; }

    [JsonPropertyName("AddressID")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? AddressIdLegacy { get; set; }

    [JsonPropertyName("Title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("CityRef")]
    public int? CityRef { get; set; }

    [JsonPropertyName("Address")]
    public string Address { get; set; } = string.Empty;

    [JsonPropertyName("PostalCode")]
    public string? PostalCode { get; set; }

    [JsonPropertyName("IsMain")]
    public bool? IsMain { get; set; }
}
