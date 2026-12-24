using System.Text.Json.Serialization;

namespace OrderService.Domain.Ports;

/// <summary>
/// Product data from CatalogService GET /v1/api/Product endpoint.
/// Maps to CatalogService.Application.Features.Products.Dtos.ProductDto.
/// Shared across sync strategies (Normal and Size).
/// </summary>
public sealed class CatalogProductDto
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = string.Empty;

	[JsonPropertyName("code")]
	public string Code { get; set; } = string.Empty;

	[JsonPropertyName("title")]
	public string Title { get; set; } = string.Empty;

	[JsonPropertyName("isActive")]
	public bool IsActive { get; set; } = true;

	/// <summary>
	/// Current stock quantity (from CatalogService aggregate).
	/// </summary>
	[JsonPropertyName("stock")]
	public decimal Stock { get; set; }

	/// <summary>
	/// Unit of measurement title (e.g., "عدد", "کیلوگرم").
	/// </summary>
	[JsonPropertyName("unit")]
	public string? Unit { get; set; }

	[JsonPropertyName("weight")]
	public decimal? Weight { get; set; }

	[JsonPropertyName("volume")]
	public decimal? Volume { get; set; }

	[JsonPropertyName("consumerFee")]
	public decimal? ConsumerFee { get; set; }

	[JsonPropertyName("isTaxExempt")]
	public bool IsTaxExempt { get; set; }

	[JsonPropertyName("taxRate")]
	public decimal? TaxRate { get; set; }

	[JsonPropertyName("dutyRate")]
	public decimal? DutyRate { get; set; }

	[JsonPropertyName("brokerSellable")]
	public bool BrokerSellable { get; set; }

	[JsonPropertyName("prices")]
	public List<CatalogProductPriceDto>? Prices { get; set; }

	[JsonPropertyName("media")]
	public List<CatalogProductMediaDto>? Media { get; set; }
}

/// <summary>
/// Price data from CatalogService ProductPriceDto.
/// </summary>
public sealed class CatalogProductPriceDto
{
	/// <summary>
	/// Price value (fee).
	/// </summary>
	[JsonPropertyName("value")]
	public decimal? Value { get; set; }

	/// <summary>
	/// Currency title (e.g., "ریال").
	/// </summary>
	[JsonPropertyName("currency")]
	public string? Currency { get; set; }

	/// <summary>
	/// Sale type title (e.g., "نقدی").
	/// </summary>
	[JsonPropertyName("saleType")]
	public string? SaleType { get; set; }

	/// <summary>
	/// Sale type ID.
	/// </summary>
	[JsonPropertyName("saleTypeId")]
	public Guid? SaleTypeId { get; set; }

	/// <summary>
	/// Unit ID.
	/// </summary>
	[JsonPropertyName("unitId")]
	public Guid? UnitId { get; set; }
}

public sealed class CatalogProductMediaDto
{
	[JsonPropertyName("url")]
	public string Url { get; set; } = string.Empty;
}
