using System;
using CatalogService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class UnitCacheWarmupJob : IDataSyncJob
{
    private readonly IUnitSyncService _syncService;
    private readonly ILogger<UnitCacheWarmupJob> _logger;

    public UnitCacheWarmupJob(IUnitSyncService syncService, ILogger<UnitCacheWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "UnitCacheWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromHours(24);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing unit cache warmup job");
        await _syncService.SyncUnitsAsync(cancellationToken).ConfigureAwait(false);
    }
}
