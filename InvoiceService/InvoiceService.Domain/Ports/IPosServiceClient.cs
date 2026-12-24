using InvoiceService.Domain.Clients;

namespace InvoiceService.Domain.Ports;

public interface IPosServiceClient
{
	Task<PosInvoicePaymentStartResult> StartInvoicePaymentAsync(
	    PosInvoicePaymentRequest request,
	    CancellationToken cancellationToken = default);
}
