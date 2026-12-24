using InvoiceService.Domain.Ports;

namespace InvoiceService.Domain.Accounting;

public sealed class NoopInvoiceAccountingWorkflow : IInvoiceAccountingWorkflow
{
	public Task EnsureInvoiceStageAsync(string invoiceId, CancellationToken cancellationToken)
		=> Task.CompletedTask;

	public Task EnsureReceiptStageAsync(
		string receiptId,
		string invoiceId,
		CancellationToken cancellationToken)
		=> Task.CompletedTask;

	public Task EnsureQuotationReceiptStageAsync(
		string receiptId,
		string quotationId,
		string gatewayToken,
		CancellationToken cancellationToken)
		=> Task.CompletedTask;
}
