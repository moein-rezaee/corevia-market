using System;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

internal sealed class ProductImagesWarmupJob : IDataSyncJob
{
    private readonly IProductMediaWarmupService _warmup;
    private readonly ILogger<ProductImagesWarmupJob> _logger;

    public ProductImagesWarmupJob(IProductMediaWarmupService warmup, ILogger<ProductImagesWarmupJob> logger)
    {
        _warmup = warmup;
        _logger = logger;
    }

    public string Name => "ProductImagesWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(1);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing {Job}", Name);
        await _warmup.WarmupNextBatchAsync(cancellationToken).ConfigureAwait(false);
    }
}

