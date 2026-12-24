using InvoiceService.Domain.Clients;

namespace InvoiceService.Domain.Ports;

public interface IPendingPosPaymentStore
{
	Task<PendingPosInvoicePayment?> GetByRequestIdAsync(
	    string requestId,
	    CancellationToken cancellationToken = default);

	Task<PendingPosInvoicePayment?> GetByCallbackTokenAsync(
	    string callbackToken,
	    CancellationToken cancellationToken = default);

	Task SavePendingAsync(
	    PendingPosInvoicePayment payment,
	    TimeSpan ttl,
	    CancellationToken cancellationToken = default);

	Task MarkCompletedAsync(
	    PendingPosInvoicePayment payment,
	    TimeSpan ttl,
	    CancellationToken cancellationToken = default);

	Task RemoveAsync(
	    PendingPosInvoicePayment payment,
	    CancellationToken cancellationToken = default);
}
