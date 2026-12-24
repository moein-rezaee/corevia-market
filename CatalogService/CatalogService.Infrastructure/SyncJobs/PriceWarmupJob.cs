using System;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class PriceWarmupJob : IDataSyncJob
{
    private readonly IPriceSyncService _syncService;
    private readonly ILogger<PriceWarmupJob> _logger;

    public PriceWarmupJob(IPriceSyncService syncService, ILogger<PriceWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "PriceWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(5);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing price warmup job");
        await _syncService.SyncAsync(cancellationToken).ConfigureAwait(false);
    }
}
