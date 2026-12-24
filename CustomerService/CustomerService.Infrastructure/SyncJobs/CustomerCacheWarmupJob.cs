using CustomerService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CustomerService.Infrastructure.SyncJobs;

internal sealed class CustomerCacheWarmupJob : IDataSyncJob
{
    private readonly ICustomerSyncService _syncService;
    private readonly ILogger<CustomerCacheWarmupJob> _logger;

    public CustomerCacheWarmupJob(ICustomerSyncService syncService, ILogger<CustomerCacheWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "CustomerCacheWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(1);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing customer cache warmup job");
        await _syncService.SyncCustomersAsync(cancellationToken).ConfigureAwait(false);
        await _syncService.SyncCategoriesAsync(cancellationToken).ConfigureAwait(false);
    }
}
