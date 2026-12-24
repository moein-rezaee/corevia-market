namespace CatalogService.Infrastructure.SepidarDB.Models;

internal sealed class PriceNoteEntity
{
	public int PriceNoteId { get; set; }
	public DateTime Date { get; set; }
	public string Title { get; set; } = string.Empty;
	public string TitleEn { get; set; } = string.Empty;
	public int Version { get; set; }
}
