using System.Diagnostics;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Didar;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.SyncJobs;

internal sealed class DidarProductSyncOrchestrator(
    IDidarProductGateway productGateway,
    IProductProjectionRepository projectionRepository,
    IProductSyncHistoryRepository historyRepository,
    IOptions<DidarSyncOptions> syncOptions,
    ILogger<DidarProductSyncOrchestrator> logger) : IDidarProductSyncOrchestrator
{
    private readonly IDidarProductGateway _productGateway = productGateway;
    private readonly IProductProjectionRepository _projectionRepository = projectionRepository;
    private readonly IProductSyncHistoryRepository _historyRepository = historyRepository;
    private readonly DidarSyncOptions _syncOptions = syncOptions.Value;
    private readonly ILogger<DidarProductSyncOrchestrator> _logger = logger;

    public async Task<ProductSyncRunResult> SyncActiveSnapshotAsync(
        string source = "ManualRun",
        CancellationToken cancellationToken = default)
    {
        var provider = ResolveProductSourceProvider();
        var pageSize = Math.Clamp(_syncOptions.ProductSync.MaxProductsPerRun, 1, 500);
        var batchId = Guid.NewGuid();
        var pageNumber = 1;
        var total = new ProductSyncRunAccumulator(batchId);

        while (true)
        {
            var projections = await _projectionRepository.GetActivePageAsync(
                provider,
                pageNumber,
                pageSize,
                cancellationToken).ConfigureAwait(false);

            if (projections.Count == 0)
            {
                break;
            }

            var products = projections.Select(p => p.ToSyncInput()).ToList();
            var result = await SyncBatchAsync(
                products,
                isInitialSync: true,
                batchId,
                source,
                cancellationToken).ConfigureAwait(false);

            total.Add(result);

            if (projections.Count < pageSize)
            {
                break;
            }

            pageNumber++;
        }

        return total.ToResult();
    }

    public async Task<ProductSyncRunResult> SyncBatchAsync(
        IReadOnlyList<DidarProductSyncInput> products,
        bool isInitialSync,
        Guid batchId,
        string source,
        CancellationToken cancellationToken = default)
    {
        var total = new ProductSyncRunAccumulator(batchId);

        foreach (var product in products)
        {
            var result = await SyncSingleAsync(
                product,
                source,
                isInitialSync,
                batchId,
                cancellationToken).ConfigureAwait(false);

            total.Add(result);
        }

        return total.ToResult();
    }

    public async Task<ProductSyncItemResult> SyncSingleAsync(
        DidarProductSyncInput product,
        string source,
        bool isInitialSync = false,
        Guid? batchId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (TryGetCommonSkipReason(product, out var skipReason))
        {
            var skipped = await AddFinalHistoryAsync(
                product,
                ProductSyncStatus.Skipped,
                didarProductId: null,
                requestPayload: null,
                responsePayload: null,
                errorMessage: skipReason,
                source,
                isInitialSync,
                batchId,
                elapsedMilliseconds: 0,
                cancellationToken).ConfigureAwait(false);

            return ToItemResult(skipped);
        }

        var latest = await _historyRepository.GetLatestByProviderProductCodeAsync(
            product.Code,
            cancellationToken).ConfigureAwait(false);

        if (ShouldSkipUnchanged(product, latest))
        {
            var skipped = await AddFinalHistoryAsync(
                product,
                ProductSyncStatus.Skipped,
                latest?.DidarProductId,
                requestPayload: null,
                responsePayload: null,
                errorMessage: "Product was already synced for the active snapshot.",
                source,
                isInitialSync,
                batchId,
                elapsedMilliseconds: 0,
                cancellationToken).ConfigureAwait(false);

            return ToItemResult(skipped);
        }

        var stopwatch = Stopwatch.StartNew();
        var entry = await AddProcessingHistoryAsync(
            product,
            source,
            isInitialSync,
            batchId,
            latest,
            cancellationToken).ConfigureAwait(false);

        try
        {
            var existing = await _productGateway.FindProductByCodeAsync(product.Code, cancellationToken).ConfigureAwait(false);
            DidarProductUpsertResult upsert;
            ProductSyncStatus status;

            if (existing is null)
            {
                if (TryGetCreateSkipReason(product, out var createSkipReason))
                {
                    stopwatch.Stop();
                    entry = await _historyRepository.UpdateAsync(entry with
                    {
                        Status = ProductSyncStatus.Skipped,
                        ErrorMessage = createSkipReason,
                        ProcessingDurationMs = stopwatch.ElapsedMilliseconds,
                        CompletedAt = DateTimeOffset.UtcNow
                    }, cancellationToken).ConfigureAwait(false);

                    return ToItemResult(entry);
                }

                upsert = await _productGateway.CreateProductAsync(product, cancellationToken).ConfigureAwait(false);
                status = ProductSyncStatus.Created;
            }
            else
            {
                upsert = await _productGateway.UpdateProductAsync(existing.DidarProductId, product, cancellationToken).ConfigureAwait(false);
                status = ProductSyncStatus.Updated;
            }

            stopwatch.Stop();
            entry = await _historyRepository.UpdateAsync(entry with
            {
                DidarProductId = upsert.DidarProductId,
                Status = status,
                RequestPayload = upsert.RawRequestPayload,
                ResponsePayload = upsert.RawResponsePayload,
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds,
                CompletedAt = DateTimeOffset.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            return ToItemResult(entry);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            var upsertException = ex as DidarProductUpsertException;
            entry = await _historyRepository.UpdateAsync(entry with
            {
                Status = ProductSyncStatus.Failed,
                ErrorMessage = ex.Message,
                ErrorStackTrace = ex.ToString(),
                RequestPayload = upsertException?.RequestPayload,
                ResponsePayload = upsertException?.ResponsePayload,
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds,
                CompletedAt = DateTimeOffset.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            _logger.LogError(ex, "Didar product sync failed for code {Code}.", product.Code);
            return ToItemResult(entry);
        }
    }

    public async Task<ProductSyncItemResult?> SyncSingleByCodeAsync(
        string code,
        string source,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var provider = ResolveProductSourceProvider();
        var projection = await _projectionRepository.GetActiveByCodeAsync(
            provider,
            code,
            cancellationToken).ConfigureAwait(false);

        if (projection is null)
        {
            return null;
        }

        return await SyncSingleAsync(
            projection.ToSyncInput(),
            source,
            isInitialSync: false,
            batchId: Guid.NewGuid(),
            cancellationToken).ConfigureAwait(false);
    }

    private Task<ProductSyncHistory> AddProcessingHistoryAsync(
        DidarProductSyncInput product,
        string source,
        bool isInitialSync,
        Guid? batchId,
        ProductSyncHistory? latest,
        CancellationToken cancellationToken)
    {
        var attempt = latest?.Status == ProductSyncStatus.Failed
            ? Math.Min(latest.Attempt + 1, Math.Max(_syncOptions.ProductSync.RetryCount, 1))
            : 1;

        return _historyRepository.AddAsync(new ProductSyncHistory
        {
            SnapshotId = product.SnapshotId,
            ProviderProductId = product.ProviderProductId,
            ProviderProductCode = product.Code,
            ProductTitle = product.Title,
            Status = ProductSyncStatus.Processing,
            StockQuantity = product.StockQuantity,
            RegularPrice = product.RegularPrice,
            Attempt = attempt,
            MaxAttempts = Math.Max(_syncOptions.ProductSync.RetryCount, 1),
            BatchId = batchId,
            IsInitialSync = isInitialSync,
            Source = source
        }, cancellationToken);
    }

    private Task<ProductSyncHistory> AddFinalHistoryAsync(
        DidarProductSyncInput product,
        ProductSyncStatus status,
        string? didarProductId,
        string? requestPayload,
        string? responsePayload,
        string? errorMessage,
        string source,
        bool isInitialSync,
        Guid? batchId,
        long elapsedMilliseconds,
        CancellationToken cancellationToken)
    {
        return _historyRepository.AddAsync(new ProductSyncHistory
        {
            SnapshotId = product.SnapshotId,
            ProviderProductId = product.ProviderProductId,
            ProviderProductCode = product.Code,
            DidarProductId = didarProductId,
            ProductTitle = product.Title,
            Status = status,
            StockQuantity = product.StockQuantity,
            RegularPrice = product.RegularPrice,
            Attempt = 1,
            MaxAttempts = Math.Max(_syncOptions.ProductSync.RetryCount, 1),
            ErrorMessage = errorMessage,
            RequestPayload = requestPayload,
            ResponsePayload = responsePayload,
            ProcessingDurationMs = elapsedMilliseconds,
            CompletedAt = DateTimeOffset.UtcNow,
            BatchId = batchId,
            IsInitialSync = isInitialSync,
            Source = source
        }, cancellationToken);
    }

    private static bool TryGetCommonSkipReason(DidarProductSyncInput product, out string reason)
    {
        if (string.IsNullOrWhiteSpace(product.Code))
        {
            reason = "Product code is required.";
            return true;
        }

        reason = string.Empty;
        return false;
    }

    private bool TryGetCreateSkipReason(DidarProductSyncInput product, out string reason)
    {
        if (!product.IsActive)
        {
            reason = "Product is inactive for create.";
            return true;
        }

        if (_syncOptions.ProductSync.RequirePositiveStock && product.StockQuantity <= 0)
        {
            reason = "Product stock is not positive for create.";
            return true;
        }

        if (_syncOptions.ProductSync.RequirePositivePrice && product.RegularPrice <= 0)
        {
            reason = "Product price is not positive for create.";
            return true;
        }

        reason = string.Empty;
        return false;
    }

    private static bool ShouldSkipUnchanged(DidarProductSyncInput product, ProductSyncHistory? latest)
    {
        if (latest is null || latest.SnapshotId != product.SnapshotId)
        {
            return false;
        }

        if (latest.Status is not (ProductSyncStatus.Created or ProductSyncStatus.Updated or ProductSyncStatus.Skipped))
        {
            return false;
        }

        return latest.StockQuantity == product.StockQuantity &&
            latest.RegularPrice == product.RegularPrice &&
            string.Equals(latest.ProductTitle, product.Title, StringComparison.Ordinal);
    }

    private string ResolveProductSourceProvider()
    {
        return string.IsNullOrWhiteSpace(_syncOptions.ProductSourceProvider)
            ? "Sepidar"
            : _syncOptions.ProductSourceProvider.Trim();
    }

    private static ProductSyncItemResult ToItemResult(ProductSyncHistory history)
    {
        return new ProductSyncItemResult(
            history.ProviderProductCode,
            history.DidarProductId,
            history.Status.ToString(),
            history.ErrorMessage);
    }

    private sealed class ProductSyncRunAccumulator(Guid batchId)
    {
        private int _created;
        private int _updated;
        private int _failed;
        private int _skipped;
        private int _processed;

        public void Add(ProductSyncRunResult result)
        {
            _created += result.Created;
            _updated += result.Updated;
            _failed += result.Failed;
            _skipped += result.Skipped;
            _processed += result.Processed;
        }

        public void Add(ProductSyncItemResult result)
        {
            _processed++;
            switch (result.Status)
            {
                case nameof(ProductSyncStatus.Created):
                    _created++;
                    break;
                case nameof(ProductSyncStatus.Updated):
                    _updated++;
                    break;
                case nameof(ProductSyncStatus.Failed):
                    _failed++;
                    break;
                case nameof(ProductSyncStatus.Skipped):
                    _skipped++;
                    break;
            }
        }

        public ProductSyncRunResult ToResult() => new(batchId, _created, _updated, _failed, _skipped, _processed);
    }
}
