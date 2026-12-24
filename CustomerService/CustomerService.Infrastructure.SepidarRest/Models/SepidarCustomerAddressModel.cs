using System.Text.Json.Serialization;

namespace CustomerService.Infrastructure.Sepidar.Models;

internal sealed class SepidarCustomerAddressModel
{
    [JsonIgnore]
    public int? AddressId => CustomerAddressId ?? AddressIdLegacy;

    [JsonPropertyName("CustomerAddressID")]
    public int? CustomerAddressId { get; set; }

    [JsonPropertyName("AddressID")]
    public int? AddressIdLegacy { get; set; }

    [JsonPropertyName("GUID")]
    public string? Guid { get; set; }


    [JsonPropertyName("Title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("IsMain")]
    public bool? IsMain { get; set; }

    [JsonPropertyName("CityRef")]
    public int? CityRef { get; set; }

    [JsonPropertyName("Address")]
    public string Address { get; set; } = string.Empty;

    [JsonPropertyName("PostalCode")]
    public string? PostalCode { get; set; }

    [JsonPropertyName("ZipCode")]
    public string? ZipCode { get; set; }

    [JsonPropertyName("Latitude")]
    public double? Latitude { get; set; }

    [JsonPropertyName("Longitude")]
    public double? Longitude { get; set; }

}
