namespace InvoiceService.Domain.Ports;

public interface IPaymentNoticeAccountingRepository
{
	Task EnsureInvoiceStageAsync(string invoiceId, CancellationToken cancellationToken);

	Task EnsureReceiptStageAsync(
		string receiptId,
		string invoiceId,
		CancellationToken cancellationToken);

	Task<PaymentNoticeAccountingApplyResult> ApplyApprovedPaymentNoticeAsync(
		PaymentNoticeAccountingApplyRequest request,
		CancellationToken cancellationToken);
}

public interface IInvoiceAccountingWorkflow
{
	Task EnsureInvoiceStageAsync(string invoiceId, CancellationToken cancellationToken);

	Task EnsureReceiptStageAsync(
		string receiptId,
		string invoiceId,
		CancellationToken cancellationToken);

	/// <summary>
	/// Accounting continuation for a Woo quotation-origin receipt. Unlike
	/// <see cref="EnsureReceiptStageAsync"/>, this never reads an invoice: all
	/// four debit/credit SL/DL references come from the customer's
	/// QuotationReceiptFlow Consul-first gateway mapping and must be valid
	/// before anything is written. See docs/specs/woo-quotation-receipt-flow.md.
	/// </summary>
	Task EnsureQuotationReceiptStageAsync(
		string receiptId,
		string quotationId,
		string gatewayToken,
		CancellationToken cancellationToken);
}

public sealed record PaymentNoticeAccountingApplyRequest(
	string ReceiptId,
	string? InvoiceId,
	string? EventId,
	decimal ReceiptAmount,
	decimal TotalAmount,
	DateTime? ApprovedAt);

public sealed record PaymentNoticeAccountingApplyResult(
	bool Applied,
	string? InvoiceId,
	string? CustomerId,
	int? CustomerPartyRef,
	int? CustomerDlRef,
	decimal Amount,
	bool Skipped = false,
	string? SkipReason = null);
