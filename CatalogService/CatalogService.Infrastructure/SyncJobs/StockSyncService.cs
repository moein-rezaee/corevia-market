using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class StockSyncService : IStockSyncService
{
    private readonly CatalogDataCache _dataCache;
    private readonly ILogger<StockSyncService> _logger;

    public StockSyncService(CatalogDataCache dataCache, ILogger<StockSyncService> logger)
    {
        _dataCache = dataCache;
        _logger = logger;
    }

    public async Task SyncStocksAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing stock cache from Sepidar");
        await _dataCache.RefreshStocksAsync(cancellationToken).ConfigureAwait(false);
    }
}
