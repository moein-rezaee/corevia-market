namespace CatalogService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for INV.Unit table
/// </summary>
internal sealed class UnitEntity
{
	public int UnitId { get; set; }
	public string Title { get; set; } = string.Empty;
	public string? TitleEn { get; set; }
	public int Version { get; set; }
}
