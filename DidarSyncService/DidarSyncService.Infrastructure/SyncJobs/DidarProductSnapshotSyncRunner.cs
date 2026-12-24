using DidarSyncService.Application.Contracts;
using Microsoft.Extensions.Logging;

namespace DidarSyncService.Infrastructure.SyncJobs;

internal sealed class DidarProductSnapshotSyncRunner(
    IProductSnapshotBuilder snapshotBuilder,
    IDidarProductSyncOrchestrator productSyncOrchestrator,
    ILogger<DidarProductSnapshotSyncRunner> logger) : IProductSnapshotSyncRunner
{
    private readonly IProductSnapshotBuilder _snapshotBuilder = snapshotBuilder;
    private readonly IDidarProductSyncOrchestrator _productSyncOrchestrator = productSyncOrchestrator;
    private readonly ILogger<DidarProductSnapshotSyncRunner> _logger = logger;

    public async Task<ProductSyncRunResult> RunOnceAsync(
        string source,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _snapshotBuilder.BuildSnapshotAsync(cancellationToken).ConfigureAwait(false);
        var result = await _productSyncOrchestrator.SyncActiveSnapshotAsync(
            source,
            cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Didar product snapshot sync completed. SnapshotId={SnapshotId}, Source={Source}, Created={Created}, Updated={Updated}, Failed={Failed}, Skipped={Skipped}, Processed={Processed}.",
            snapshot.Id,
            source,
            result.Created,
            result.Updated,
            result.Failed,
            result.Skipped,
            result.Processed);

        return result;
    }
}
