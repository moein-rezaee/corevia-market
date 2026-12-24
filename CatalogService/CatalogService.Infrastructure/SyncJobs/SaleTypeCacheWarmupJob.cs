using System;
using CatalogService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class SaleTypeCacheWarmupJob : IDataSyncJob
{
    private readonly ISaleTypeSyncService _syncService;
    private readonly ILogger<SaleTypeCacheWarmupJob> _logger;

    public SaleTypeCacheWarmupJob(ISaleTypeSyncService syncService, ILogger<SaleTypeCacheWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "SaleTypeCacheWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromHours(24);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing sale type cache warmup job");
        await _syncService.SyncSaleTypesAsync(cancellationToken).ConfigureAwait(false);
    }
}
