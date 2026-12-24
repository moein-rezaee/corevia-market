using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DidarSyncService.Domain.Ports;

namespace DidarSyncService.Infrastructure.Sepidar.Models;

internal sealed class SepidarProductDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("stock")]
    public decimal Stock { get; set; }

    [JsonPropertyName("stockQuantity")]
    public decimal? StockQuantity { get; set; }

    [JsonPropertyName("regularPrice")]
    public decimal? RegularPrice { get; set; }

    [JsonPropertyName("consumerFee")]
    public decimal? ConsumerFee { get; set; }

    [JsonPropertyName("unitTitle")]
    public string? UnitTitle { get; set; }

    [JsonPropertyName("categoryTitle")]
    public string? CategoryTitle { get; set; }

    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    [JsonPropertyName("weight")]
    public decimal? Weight { get; set; }

    [JsonPropertyName("prices")]
    public List<SepidarProductPriceDto>? Prices { get; set; }

    [JsonPropertyName("media")]
    public List<SepidarProductMediaDto>? Media { get; set; }
}

internal sealed class SepidarProductPriceDto
{
    [JsonPropertyName("value")]
    public decimal? Value { get; set; }
}

internal sealed class SepidarProductMediaDto
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
}

internal static class SepidarProductMapper
{
    public static DidarProductSyncInput ToDidarProductSyncInput(this SepidarProductDto source, string rawPayload)
    {
        var regularPrice = source.RegularPrice
            ?? source.ConsumerFee
            ?? source.Prices?.FirstOrDefault(p => p.Value.HasValue)?.Value
            ?? 0;

        return new DidarProductSyncInput
        {
            ProviderProductId = source.Id.Trim(),
            Code = source.Code.Trim(),
            Title = source.Title.Trim(),
            Description = Normalize(source.Description),
            IsActive = source.IsActive,
            StockQuantity = source.StockQuantity ?? source.Stock,
            RegularPrice = regularPrice,
            UnitTitle = Normalize(source.UnitTitle),
            CategoryTitle = Normalize(source.CategoryTitle),
            ImageUrl = Normalize(source.ImageUrl) ?? source.Media?.FirstOrDefault(m => !string.IsNullOrWhiteSpace(m.Url))?.Url.Trim(),
            Weight = source.Weight,
            RawVersionHash = ComputeSha256(rawPayload),
            RawPayload = rawPayload
        };
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string ComputeSha256(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
