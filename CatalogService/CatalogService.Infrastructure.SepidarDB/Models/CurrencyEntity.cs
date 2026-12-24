namespace CatalogService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for GNR.Currency table
/// </summary>
internal sealed class CurrencyEntity
{
	public int CurrencyId { get; set; }
	public string Title { get; set; } = string.Empty;
	public string? TitleEn { get; set; }
	public int ExchangeUnit { get; set; }
	public int PrecisionCount { get; set; }
	public string? PrecisionName { get; set; }
	public string? PrecisionNameEn { get; set; }
	public int Version { get; set; }
}
