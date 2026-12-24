using System;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class ProductWarmupJob : IDataSyncJob
{
    private readonly IProductSyncService _syncService;
    private readonly ILogger<ProductWarmupJob> _logger;

    public ProductWarmupJob(IProductSyncService syncService, ILogger<ProductWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "ProductWarmup";
    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(1);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing {Job}", Name);
        await _syncService.SyncAsync(cancellationToken).ConfigureAwait(false);
    }
}
