using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class UnitSyncService : IUnitSyncService
{
    private readonly CatalogDataCache _dataCache;
    private readonly ILogger<UnitSyncService> _logger;

    public UnitSyncService(CatalogDataCache dataCache, ILogger<UnitSyncService> logger)
    {
        _dataCache = dataCache;
        _logger = logger;
    }

    public async Task SyncUnitsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing catalog units cache from Sepidar");
        await _dataCache.RefreshUnitsAsync(cancellationToken).ConfigureAwait(false);
    }
}
