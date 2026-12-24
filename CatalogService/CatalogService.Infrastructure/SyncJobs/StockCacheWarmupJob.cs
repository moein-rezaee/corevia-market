using System;
using CatalogService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class StockCacheWarmupJob : IDataSyncJob
{
    private readonly IStockSyncService _syncService;
    private readonly ILogger<StockCacheWarmupJob> _logger;

    public StockCacheWarmupJob(IStockSyncService syncService, ILogger<StockCacheWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "StockCacheWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromHours(24);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing stock cache warmup job");
        await _syncService.SyncStocksAsync(cancellationToken).ConfigureAwait(false);
    }
}
