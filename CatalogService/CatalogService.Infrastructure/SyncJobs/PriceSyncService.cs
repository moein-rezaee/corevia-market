using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class PriceSyncService : IPriceSyncService
{
    private readonly CatalogDataCache _dataCache;
    private readonly ILogger<PriceSyncService> _logger;

    public PriceSyncService(CatalogDataCache dataCache, ILogger<PriceSyncService> logger)
    {
        _dataCache = dataCache;
        _logger = logger;
    }

    public async Task SyncAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing prices cache from Sepidar");
        await _dataCache.RefreshPricesAsync(cancellationToken).ConfigureAwait(false);
    }
}
