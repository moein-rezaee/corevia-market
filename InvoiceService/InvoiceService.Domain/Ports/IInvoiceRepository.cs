using InvoiceService.Domain.Entities;

namespace InvoiceService.Domain.Ports;

public interface IInvoiceRepository
{
    Task<Invoice> CreateAsync(Invoice draft, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Invoice>> CreateBatchAsync(IReadOnlyCollection<Invoice> drafts, CancellationToken cancellationToken);
    Task<Invoice> CreateBasedOnQuotationAsync(string quotationId, CancellationToken cancellationToken);
    Task<Invoice?> GetByIdAsync(string id, CancellationToken cancellationToken);
    /// <summary>
    /// دریافت فاکتور با اقلام کامل مستقیم از upstream (بدون کش)
    /// </summary>
    Task<Invoice?> GetByIdWithItemsAsync(string id, CancellationToken cancellationToken);
    Task RefreshAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Invoice>> GetAllAsync(CancellationToken cancellationToken);
    Task<(IReadOnlyCollection<Invoice> Items, int TotalCount)> GetPagedAsync(
        string? customerId,
        string? orderId,
        bool? isPaid,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);
    
    /// <summary>
    /// Gets paged invoices from cache only (without triggering external API calls).
    /// Returns empty result if cache is not available.
    /// Useful for operations that should not block on slow external API calls.
    /// </summary>
    Task<(IReadOnlyCollection<Invoice> Items, int TotalCount)> GetPagedFromCacheAsync(
        string? customerId,
        string? orderId,
        bool? isPaid,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);
}
