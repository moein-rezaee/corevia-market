namespace InvoiceService.Domain.Ports;

public interface IApprovedInvoiceReceiptService
{
	Task<string> CreateInvoiceOnlyReceiptAsync(
	    string invoiceId,
	    int? invoiceNumber,
	    DateTime? paymentDate,
	    CancellationToken cancellationToken = default);

	Task<string> CreateApprovedReceiptAsync(
	    string invoiceId,
	    string requestId,
	    string transactionReference,
	    int? invoiceNumber,
	    DateTime? paymentDate,
	    decimal? paidAmount,
	    CancellationToken cancellationToken = default,
	    bool allowTestApproval = false);
}
