using System.Text.Json.Serialization;

namespace CustomerService.Infrastructure.Sepidar.Models;

internal sealed class SepidarCustomerCategoryModel
{
    [JsonPropertyName("CustomerGroupingID")]
    public int Id { get; set; }

    [JsonPropertyName("Title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("Code")]
    public long? Code { get; set; }
}
