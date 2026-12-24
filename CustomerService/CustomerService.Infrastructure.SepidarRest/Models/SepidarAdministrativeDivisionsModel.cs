using System.Text.Json.Serialization;

namespace CustomerService.Infrastructure.Sepidar.Models;

internal sealed class SepidarAdministrativeDivisionsModel
{
    [JsonPropertyName("Countries")]
    public List<SepidarCountryModel> Countries { get; set; } = new();

    [JsonPropertyName("Provinces")]
    public List<SepidarProvinceModel> Provinces { get; set; } = new();

    [JsonPropertyName("Cities")]
    public List<SepidarCityModel> Cities { get; set; } = new();
}

internal sealed class SepidarCountryModel
{
    [JsonPropertyName("ID")]
    public int Id { get; set; }

    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("IsoCode")]
    public string? IsoCode { get; set; }
}

internal sealed class SepidarProvinceModel
{
    [JsonPropertyName("ID")]
    public int Id { get; set; }

    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("CountryID")]
    public int CountryId { get; set; }

    [JsonPropertyName("Code")]
    public string? Code { get; set; }
}

internal sealed class SepidarCityModel
{
    [JsonPropertyName("ID")]
    public int Id { get; set; }

    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("ProvinceID")]
    public int ProvinceId { get; set; }

    [JsonPropertyName("CountryID")]
    public int CountryId { get; set; }
}
