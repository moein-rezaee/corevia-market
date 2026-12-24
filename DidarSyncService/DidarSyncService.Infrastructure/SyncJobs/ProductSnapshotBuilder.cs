using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.SyncJobs;

internal sealed class ProductSnapshotBuilder(
    ISepidarProductSource productSource,
    IProductSnapshotRepository snapshotRepository,
    IProductProjectionRepository projectionRepository,
    IOptions<DidarSyncOptions> syncOptions,
    ILogger<ProductSnapshotBuilder> logger) : IProductSnapshotBuilder
{
    private const int DefaultSnapshotPageSize = 100;

    private readonly ISepidarProductSource _productSource = productSource;
    private readonly IProductSnapshotRepository _snapshotRepository = snapshotRepository;
    private readonly IProductProjectionRepository _projectionRepository = projectionRepository;
    private readonly DidarSyncOptions _syncOptions = syncOptions.Value;
    private readonly ILogger<ProductSnapshotBuilder> _logger = logger;

    public async Task<ProductSnapshot> BuildSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var provider = string.IsNullOrWhiteSpace(_syncOptions.ProductSourceProvider)
            ? "Sepidar"
            : _syncOptions.ProductSourceProvider.Trim();

        var previousActive = await _snapshotRepository.GetActiveAsync(provider, cancellationToken);
        var snapshot = await _snapshotRepository.AddBuildingSnapshotAsync(provider, cancellationToken);

        _logger.LogInformation(
            "Building Didar product snapshot {SnapshotId} for provider {Provider} version {Version}.",
            snapshot.Id,
            provider,
            snapshot.Version);

        try
        {
            var pageSize = Math.Clamp(_syncOptions.ProductSync.MaxProductsPerRun, 1, 500);
            if (pageSize <= 0)
            {
                pageSize = DefaultSnapshotPageSize;
            }

            var products = await _productSource.FetchAllProductsForSnapshotAsync(pageSize, cancellationToken);
            ValidateProducts(products);

            var projections = products
                .Select(product => ProductProjection.FromSyncInput(provider, snapshot.Id, product))
                .ToList();

            await _projectionRepository.AddRangeAsync(projections, cancellationToken);
            await _snapshotRepository.ArchiveActiveSnapshotsExceptAsync(provider, snapshot.Id, cancellationToken);

            snapshot = await _snapshotRepository.UpdateAsync(snapshot with
            {
                Status = ProductSnapshotStatus.Completed,
                IsActive = true,
                TotalProducts = projections.Count,
                FailedProducts = 0,
                CompletedAt = DateTimeOffset.UtcNow,
                ErrorMessage = null
            }, cancellationToken);

            if (previousActive is not null)
            {
                await _projectionRepository.SoftDeleteBySnapshotAsync(previousActive.Id, cancellationToken);
            }

            _logger.LogInformation(
                "Completed Didar product snapshot {SnapshotId}. TotalProducts={TotalProducts}.",
                snapshot.Id,
                snapshot.TotalProducts);

            return snapshot;
        }
        catch (Exception ex)
        {
            await _snapshotRepository.UpdateAsync(snapshot with
            {
                Status = ProductSnapshotStatus.Failed,
                IsActive = false,
                CompletedAt = DateTimeOffset.UtcNow,
                ErrorMessage = ex.Message
            }, cancellationToken);

            _logger.LogError(ex, "Didar product snapshot {SnapshotId} failed for provider {Provider}.", snapshot.Id, provider);
            throw;
        }
    }

    private static void ValidateProducts(IReadOnlyCollection<DidarProductSyncInput> products)
    {
        var duplicates = products
            .Where(product => !string.IsNullOrWhiteSpace(product.Code))
            .GroupBy(product => product.Code.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .Take(20)
            .ToArray();

        if (duplicates.Length > 0)
        {
            throw new InvalidOperationException(
                $"Sepidar product source returned duplicate product codes: {string.Join(", ", duplicates)}.");
        }
    }
}
