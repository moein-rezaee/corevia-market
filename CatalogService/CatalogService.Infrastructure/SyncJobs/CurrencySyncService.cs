using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Cache;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class CurrencySyncService : ICurrencySyncService
{
    private readonly CatalogDataCache _dataCache;
    private readonly ILogger<CurrencySyncService> _logger;

    public CurrencySyncService(CatalogDataCache dataCache, ILogger<CurrencySyncService> logger)
    {
        _dataCache = dataCache;
        _logger = logger;
    }

    public async Task SyncCurrenciesAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing currency cache from Sepidar");
        await _dataCache.RefreshCurrenciesAsync(cancellationToken).ConfigureAwait(false);
    }
}
