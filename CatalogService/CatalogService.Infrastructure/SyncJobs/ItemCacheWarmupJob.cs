using System;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class ItemCacheWarmupJob : IDataSyncJob
{
    private readonly IItemSyncService _syncService;
    private readonly ILogger<ItemCacheWarmupJob> _logger;

    public ItemCacheWarmupJob(IItemSyncService syncService, ILogger<ItemCacheWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "ItemCacheWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(1);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing item cache warmup job");
        await _syncService.SyncItemsAsync(cancellationToken).ConfigureAwait(false);
    }
}
