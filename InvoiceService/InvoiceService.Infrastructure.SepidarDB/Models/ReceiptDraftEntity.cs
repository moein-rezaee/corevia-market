namespace InvoiceService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for TRS.ReceiptDraft table
/// </summary>
internal sealed class ReceiptDraftEntity
{
	public int ReceiptDraftId { get; set; }
	public int ReceiptHeaderRef { get; set; }
	public DateTime? Date { get; set; }
	public string? Description { get; set; }
	public string? Number { get; set; }
	public int? BankAccountRef { get; set; }
	public decimal? Amount { get; set; }
	public int Version { get; set; }
	public int HeaderNumber { get; set; }
	public DateTime HeaderDate { get; set; }
	public int CurrencyRef { get; set; }
	public decimal Rate { get; set; }
	public decimal AmountInBaseCurrency { get; set; }

	// Navigation property
	public ReceiptEntity? Receipt { get; set; }
}
