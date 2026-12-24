using DidarSyncService.Domain.Ports;

namespace DidarSyncService.Application.Contracts;

public interface IDidarOrderSyncOrchestrator
{
    Task<OrderSyncRunResult> SyncPendingOrdersAsync(CancellationToken cancellationToken = default);

    Task<OrderSyncRunResult> SyncBatchAsync(
        IReadOnlyList<DidarOrderSyncInput> orders,
        Guid batchId,
        string source,
        CancellationToken cancellationToken = default);

    Task<OrderSyncItemResult> SyncOrderAsync(
        DidarOrderSyncInput order,
        string source,
        Guid? batchId = null,
        CancellationToken cancellationToken = default);

    Task<OrderSyncItemResult?> SyncOrderByDidarOrderIdAsync(
        string didarOrderId,
        string source,
        CancellationToken cancellationToken = default);
}

public sealed record OrderSyncRunResult(
    Guid BatchId,
    int Success,
    int Failed,
    int Skipped,
    int NotMapped,
    int Processed);

public sealed record OrderSyncItemResult(
    string DidarOrderId,
    string? OrderNumber,
    string Status,
    string? SepidarOrderId,
    string? SepidarInvoiceId,
    string? ErrorMessage);
