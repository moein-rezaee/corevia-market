using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.Cache;
using Microsoft.Extensions.Logging;

namespace CustomerService.Infrastructure.SyncJobs;

internal sealed class CustomerSyncService : ICustomerSyncService
{
    private readonly SepidarDataCache _dataCache;
    private readonly ILogger<CustomerSyncService> _logger;

    public CustomerSyncService(SepidarDataCache dataCache, ILogger<CustomerSyncService> logger)
    {
        _dataCache = dataCache;
        _logger = logger;
    }

    public async Task SyncCustomersAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing customer cache from Sepidar");
        await _dataCache.RefreshCustomersAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SyncCategoriesAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing category cache from Sepidar");
        await _dataCache.RefreshCategoriesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SyncAdministrativeDivisionsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Refreshing administrative divisions cache from Sepidar");
        await _dataCache.RefreshAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
    }
}
