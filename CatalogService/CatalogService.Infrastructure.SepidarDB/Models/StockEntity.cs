namespace CatalogService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for INV.Stock table
/// </summary>
internal sealed class StockEntity
{
	public int StockId { get; set; }
	public int Code { get; set; }
	public string Title { get; set; } = string.Empty;
	public string? TitleEn { get; set; }
	public string? StockClerk { get; set; }
	public string? Phone { get; set; }
	public string? Address { get; set; }
	public string? AddressEn { get; set; }
	public int? AccountSLRef { get; set; }
	public bool IsActive { get; set; } = true;
	public int Version { get; set; }
}
