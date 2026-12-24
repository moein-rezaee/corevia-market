namespace InvoiceService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for RPA.ReceiptHeader table
/// </summary>
internal sealed class ReceiptEntity
{
	public int ReceiptHeaderId { get; set; }
	public int Type { get; set; }
	public int? AccountSlRef { get; set; }
	public int DlRef { get; set; }
	public int Number { get; set; }
	public int CurrencyRef { get; set; }
	public string? Guid { get; set; }
	public DateTime Date { get; set; }
	public string Description { get; set; } = string.Empty;
	public decimal Discount { get; set; }
	public decimal TotalAmount { get; set; }
	public int ItemType { get; set; }
	public int State { get; set; }
	public string CreatorForm { get; set; } = "Corevia";
	public int? Creator { get; set; }
	public DateTime? CreationDate { get; set; }
	public int? LastModifier { get; set; }
	public DateTime? LastModificationDate { get; set; }
	public int Version { get; set; }
	public decimal Rate { get; set; }
	public decimal AmountInBaseCurrency { get; set; }
	public decimal? Amount { get; set; }
	public int FiscalYearRef { get; set; }
	public int? VoucherRef { get; set; }
	public decimal? TotalAmountInBaseCurrency { get; set; }
	public decimal? ReceiptAmount { get; set; }

	// Navigation properties
	public ICollection<ReceiptDraftEntity> Drafts { get; set; } = new List<ReceiptDraftEntity>();
	public ICollection<ReceiptPosEntity> PosPayments { get; set; } = new List<ReceiptPosEntity>();
}
