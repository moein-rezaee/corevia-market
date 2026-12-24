using DataSyncExtension.Abstractions;
using InvoiceService.Infrastructure.SepidarRest.Cache;
using Microsoft.Extensions.Logging;

namespace InvoiceService.Infrastructure.SepidarRest.SyncJobs;

internal sealed class InvoiceCacheWarmupJob : IDataSyncJob
{
    private readonly InvoiceDataCache _cache;
    private readonly ILogger<InvoiceCacheWarmupJob> _logger;

    public InvoiceCacheWarmupJob(InvoiceDataCache cache, ILogger<InvoiceCacheWarmupJob> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public string Name => "InvoiceCacheWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(5);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing invoice cache warmup job");
        await _cache.RefreshInvoicesAsync(cancellationToken).ConfigureAwait(false);
    }
}
