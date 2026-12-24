using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class ProductSyncService : IProductSyncService
{
    private readonly CatalogDataCache _dataCache;
    private readonly ILogger<ProductSyncService> _logger;

    public ProductSyncService(CatalogDataCache dataCache, ILogger<ProductSyncService> logger)
    {
        _dataCache = dataCache;
        _logger = logger;
    }

    public async Task SyncAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing products cache from Sepidar sources");
        await _dataCache.RefreshProductsAsync(cancellationToken).ConfigureAwait(false);
    }
}
