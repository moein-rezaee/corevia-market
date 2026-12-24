using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class ItemSyncService : IItemSyncService
{
    private readonly CatalogDataCache _dataCache;
    private readonly ILogger<ItemSyncService> _logger;

    public ItemSyncService(CatalogDataCache dataCache, ILogger<ItemSyncService> logger)
    {
        _dataCache = dataCache;
        _logger = logger;
    }

    public async Task SyncItemsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing items cache from Sepidar");
        await _dataCache.RefreshItemsAsync(cancellationToken).ConfigureAwait(false);
    }
}
