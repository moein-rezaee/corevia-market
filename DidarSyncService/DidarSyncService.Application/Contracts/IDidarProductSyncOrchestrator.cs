using DidarSyncService.Domain.Ports;

namespace DidarSyncService.Application.Contracts;

public interface IDidarProductSyncOrchestrator
{
    Task<ProductSyncRunResult> SyncActiveSnapshotAsync(
        string source = "ManualRun",
        CancellationToken cancellationToken = default);

    Task<ProductSyncRunResult> SyncBatchAsync(
        IReadOnlyList<DidarProductSyncInput> products,
        bool isInitialSync,
        Guid batchId,
        string source,
        CancellationToken cancellationToken = default);

    Task<ProductSyncItemResult> SyncSingleAsync(
        DidarProductSyncInput product,
        string source,
        bool isInitialSync = false,
        Guid? batchId = null,
        CancellationToken cancellationToken = default);

    Task<ProductSyncItemResult?> SyncSingleByCodeAsync(
        string code,
        string source,
        CancellationToken cancellationToken = default);
}

public sealed record ProductSyncRunResult(
    Guid BatchId,
    int Created,
    int Updated,
    int Failed,
    int Skipped,
    int Processed);

public sealed record ProductSyncItemResult(
    string ProviderProductCode,
    string? DidarProductId,
    string Status,
    string? ErrorMessage);
