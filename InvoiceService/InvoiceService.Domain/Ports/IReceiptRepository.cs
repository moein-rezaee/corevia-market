using InvoiceService.Domain.Entities;

namespace InvoiceService.Domain.Ports;

public interface IReceiptRepository
{
    Task<Receipt> CreateBasedOnInvoiceAsync(Receipt receipt, CancellationToken cancellationToken);

    Task<Receipt> CreateStandaloneAsync(Receipt receipt, CancellationToken cancellationToken);

    /// <summary>
    /// Creates (or, if the quotation was already processed, returns) the
    /// Woo quotation-origin receipt. No invoice reference is written or
    /// fabricated. See docs/specs/woo-quotation-receipt-flow.md.
    /// </summary>
    Task<Receipt> CreateBasedOnQuotationAsync(QuotationReceipt request, CancellationToken cancellationToken);

    /// <summary>
    /// Read-only lookup: null if no receipt has been created for this
    /// quotation yet. Used by Sync's order-completion checkpoint to wait for
    /// InvoiceService's asynchronous receipt creation instead of creating a
    /// receipt itself. See docs/specs/woo-quotation-receipt-flow.md.
    /// </summary>
    Task<Receipt?> GetByQuotationIdAsync(string quotationId, CancellationToken cancellationToken);
}
