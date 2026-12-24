namespace InvoiceService.Infrastructure.SepidarDB.Models;

internal sealed class PaymentNoticeAccountingApplicationEntity
{
	public int ReceiptHeaderRef { get; set; }
	public int InvoiceRef { get; set; }
	public int CustomerPartyRef { get; set; }
	public int CustomerDlRef { get; set; }
	public decimal Amount { get; set; }
	public string? EventId { get; set; }
	public DateTime AppliedAt { get; set; }
}
