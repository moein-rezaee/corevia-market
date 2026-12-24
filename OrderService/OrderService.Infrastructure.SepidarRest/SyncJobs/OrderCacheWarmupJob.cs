using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.Cache;

namespace OrderService.Infrastructure.SepidarRest.SyncJobs;

internal sealed class OrderCacheWarmupJob : IDataSyncJob
{
    private readonly OrderDataCache _cache;
    private readonly ILogger<OrderCacheWarmupJob> _logger;

    public OrderCacheWarmupJob(OrderDataCache cache, ILogger<OrderCacheWarmupJob> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public string Name => "OrderCacheWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(5);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing order cache warmup job");
        await _cache.RefreshOrdersAsync(cancellationToken).ConfigureAwait(false);
    }
}
