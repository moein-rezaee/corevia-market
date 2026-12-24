namespace InvoiceService.Api.Contracts.PosPayments;

public sealed class ConfirmPosInvoicePaymentRequest
{
	public string RequestId { get; init; } = string.Empty;
	public string InvoiceId { get; init; } = string.Empty;
	public int? InvoiceNumber { get; init; }
	public DateTime? PaidAt { get; init; }
	public decimal? Amount { get; init; }
	public string? TransactionReference { get; init; }
	public string? ResponseCode { get; init; }
	public string? Message { get; init; }
	public bool IsSuccessful { get; init; } = true;
}
