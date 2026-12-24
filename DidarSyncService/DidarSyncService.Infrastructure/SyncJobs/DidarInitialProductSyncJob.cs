using DataSyncExtension.Abstractions;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Ports;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.SyncJobs;

internal sealed class DidarInitialProductSyncJob(
    IProductSnapshotSyncRunner productSnapshotSyncRunner,
    IProductSyncHistoryRepository historyRepository,
    IOptions<DidarSyncOptions> syncOptions,
    IOptions<CatalogSyncOptions> catalogOptions,
    ILogger<DidarInitialProductSyncJob> logger) : IDataSyncJob
{
    private readonly IProductSnapshotSyncRunner _productSnapshotSyncRunner = productSnapshotSyncRunner;
    private readonly IProductSyncHistoryRepository _historyRepository = historyRepository;
    private readonly DidarSyncOptions _syncOptions = syncOptions.Value;
    private readonly CatalogSyncOptions _catalogOptions = catalogOptions.Value;
    private readonly ILogger<DidarInitialProductSyncJob> _logger = logger;

    public string Name => "DidarInitialProductSync";

    public TimeSpan DefaultInterval => TimeSpan.FromDays(3650);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        if (!_syncOptions.Jobs.EnableInitialProductSyncOnStartup)
        {
            return;
        }

        if (!_catalogOptions.Enabled)
        {
            _logger.LogInformation("Didar initial product sync is disabled because CatalogSync is disabled.");
            return;
        }

        if (await _historyRepository.HasCompletedInitialSyncAsync(cancellationToken).ConfigureAwait(false))
        {
            _logger.LogInformation("Didar initial product sync already completed. Skipping startup run.");
            return;
        }

        var result = await _productSnapshotSyncRunner.RunOnceAsync(
            "StartupInitialProductSync",
            cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Didar initial product sync completed. Batch={BatchId}, Created={Created}, Updated={Updated}, Failed={Failed}, Skipped={Skipped}, Processed={Processed}.",
            result.BatchId,
            result.Created,
            result.Updated,
            result.Failed,
            result.Skipped,
            result.Processed);

        if (result.Failed > 0)
        {
            throw new InvalidOperationException(
                $"Didar initial product sync batch {result.BatchId} completed with {result.Failed} failed product(s).");
        }
    }
}
