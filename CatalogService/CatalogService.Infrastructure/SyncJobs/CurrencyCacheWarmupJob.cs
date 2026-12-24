using System;
using CatalogService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class CurrencyCacheWarmupJob : IDataSyncJob
{
    private readonly ICurrencySyncService _syncService;
    private readonly ILogger<CurrencyCacheWarmupJob> _logger;

    public CurrencyCacheWarmupJob(ICurrencySyncService syncService, ILogger<CurrencyCacheWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "CurrencyCacheWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromHours(24);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing currency cache warmup job");
        await _syncService.SyncCurrenciesAsync(cancellationToken).ConfigureAwait(false);
    }
}
