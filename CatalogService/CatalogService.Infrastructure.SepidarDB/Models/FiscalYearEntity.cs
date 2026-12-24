namespace CatalogService.Infrastructure.SepidarDB.Models;

internal sealed class FiscalYearEntity
{
	public int FiscalYearId { get; set; }
	public string Title { get; set; } = string.Empty;
	public string TitleEn { get; set; } = string.Empty;
	public DateTime StartDate { get; set; }
	public DateTime EndDate { get; set; }
	public int Status { get; set; }
	public int Version { get; set; }
}
