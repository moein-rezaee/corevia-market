using DataSyncExtension.Abstractions;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.SyncJobs;

internal sealed class DidarOrderSyncJob(
    IDidarOrderSyncOrchestrator orderSyncOrchestrator,
    IOptions<DidarSyncOptions> syncOptions,
    IOptions<CatalogSyncOptions> catalogOptions,
    ILogger<DidarOrderSyncJob> logger) : IDataSyncJob
{
    private readonly IDidarOrderSyncOrchestrator _orderSyncOrchestrator = orderSyncOrchestrator;
    private readonly DidarSyncOptions _syncOptions = syncOptions.Value;
    private readonly CatalogSyncOptions _catalogOptions = catalogOptions.Value;
    private readonly ILogger<DidarOrderSyncJob> _logger = logger;

    public string Name => "DidarOrderSync";

    public TimeSpan DefaultInterval => TimeSpan.FromSeconds(Math.Max(30, _syncOptions.Jobs.OrderSyncIntervalSeconds));

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        if (!_syncOptions.Jobs.EnableOrderSyncJob || !_catalogOptions.Enabled)
        {
            return;
        }

        var result = await _orderSyncOrchestrator.SyncPendingOrdersAsync(cancellationToken).ConfigureAwait(false);
        if (result.Processed == 0)
        {
            _logger.LogDebug("DidarOrderSync completed with no orders to process. Batch={BatchId}", result.BatchId);
            return;
        }

        _logger.LogInformation(
            "DidarOrderSync batch {BatchId} completed. Success={Success}, Failed={Failed}, Skipped={Skipped}, NotMapped={NotMapped}, Processed={Processed}",
            result.BatchId,
            result.Success,
            result.Failed,
            result.Skipped,
            result.NotMapped,
            result.Processed);
    }
}
