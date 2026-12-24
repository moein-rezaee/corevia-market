namespace InvoiceService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for RPA.ReceiptPos, the Sepidar payment detail for a POS receipt.
/// </summary>
internal sealed class ReceiptPosEntity
{
	public int ReceiptPosId { get; set; }
	public int PosRef { get; set; }
	public decimal Amount { get; set; }
	public int State { get; set; }
	public int Version { get; set; }
	public int ReceiptHeaderRef { get; set; }
	public int HeaderNumber { get; set; }
	public DateTime HeaderDate { get; set; }
	public int CurrencyRef { get; set; }
	public decimal Rate { get; set; }
	public decimal AmountInBaseCurrency { get; set; }
	public string? TrackingCode { get; set; }

	public ReceiptEntity? Receipt { get; set; }
}
