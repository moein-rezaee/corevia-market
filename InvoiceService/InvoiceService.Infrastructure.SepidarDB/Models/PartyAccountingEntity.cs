namespace InvoiceService.Infrastructure.SepidarDB.Models;

internal sealed class PartyAccountingEntity
{
	public int PartyId { get; set; }
	public int DLRef { get; set; }
	public decimal? CustomerRemaining { get; set; }
	public int Version { get; set; }
	public int LastModifier { get; set; }
	public DateTime LastModificationDate { get; set; }
}
