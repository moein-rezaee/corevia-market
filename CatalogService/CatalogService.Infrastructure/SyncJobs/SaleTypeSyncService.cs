using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class SaleTypeSyncService : ISaleTypeSyncService
{
    private readonly CatalogDataCache _dataCache;
    private readonly ILogger<SaleTypeSyncService> _logger;

    public SaleTypeSyncService(CatalogDataCache dataCache, ILogger<SaleTypeSyncService> logger)
    {
        _dataCache = dataCache;
        _logger = logger;
    }

    public async Task SyncSaleTypesAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing sale type cache from Sepidar");
        await _dataCache.RefreshSaleTypesAsync(cancellationToken).ConfigureAwait(false);
    }
}
