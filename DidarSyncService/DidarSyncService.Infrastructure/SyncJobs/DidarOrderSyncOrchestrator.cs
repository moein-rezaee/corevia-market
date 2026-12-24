using System.Diagnostics;
using System.Text.Json;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.SyncJobs;

internal sealed class DidarOrderSyncOrchestrator(
    IDidarOrderSource orderSource,
    ISepidarOrderDispatcher orderDispatcher,
    IOrderSyncHistoryRepository historyRepository,
    IProductSyncHistoryRepository productSyncHistoryRepository,
    IOptions<DidarSyncOptions> syncOptions,
    ILogger<DidarOrderSyncOrchestrator> logger) : IDidarOrderSyncOrchestrator
{
    private readonly IDidarOrderSource _orderSource = orderSource;
    private readonly ISepidarOrderDispatcher _orderDispatcher = orderDispatcher;
    private readonly IOrderSyncHistoryRepository _historyRepository = historyRepository;
    private readonly IProductSyncHistoryRepository _productSyncHistoryRepository = productSyncHistoryRepository;
    private readonly DidarSyncOptions _syncOptions = syncOptions.Value;
    private readonly ILogger<DidarOrderSyncOrchestrator> _logger = logger;

    public async Task<OrderSyncRunResult> SyncPendingOrdersAsync(CancellationToken cancellationToken = default)
    {
        if (!await ProductSyncGatePassedAsync(cancellationToken).ConfigureAwait(false))
        {
            var waitingBatchId = Guid.NewGuid();
            _logger.LogInformation("Didar order sync is waiting for a completed active product snapshot.");
            return new OrderSyncRunResult(waitingBatchId, 0, 0, 0, 0, 0);
        }

        var batchId = Guid.NewGuid();
        var maxOrders = Math.Clamp(_syncOptions.OrderSync.MaxOrdersPerRun, 1, 500);
        var retryable = await _historyRepository.GetRetryableAsync(maxOrders, cancellationToken).ConfigureAwait(false);
        var retryIds = retryable
            .Where(h => h.Attempt < Math.Max(_syncOptions.OrderSync.RetryCount, 1))
            .Select(h => h.DidarOrderId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var retryOrders = await _orderSource.FetchOrdersByIdsAsync(retryIds, cancellationToken).ConfigureAwait(false);
        var remainingNewOrderCapacity = Math.Max(maxOrders - retryOrders.Count, 0);
        var newOrders = remainingNewOrderCapacity == 0
            ? Array.Empty<DidarOrderSyncInput>()
            : await _orderSource.FetchOrdersAsync(
                changedAfter: null,
                statuses: null,
                maxItems: remainingNewOrderCapacity,
                cancellationToken).ConfigureAwait(false);

        var orders = retryOrders
            .Concat(newOrders)
            .GroupBy(o => o.DidarOrderId, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .Take(maxOrders)
            .ToList();

        return await SyncBatchAsync(orders, batchId, "BackgroundJob", cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrderSyncRunResult> SyncBatchAsync(
        IReadOnlyList<DidarOrderSyncInput> orders,
        Guid batchId,
        string source,
        CancellationToken cancellationToken = default)
    {
        var accumulator = new OrderSyncRunAccumulator(batchId);

        foreach (var order in orders)
        {
            var result = await SyncOrderAsync(order, source, batchId, cancellationToken).ConfigureAwait(false);
            if (result.Status is nameof(OrderSyncStatus.Success) or nameof(OrderSyncStatus.Skipped))
            {
                await _orderSource.AdvanceProcessedCursorAsync([order], cancellationToken).ConfigureAwait(false);
            }

            accumulator.Add(result);
        }

        return accumulator.ToResult();
    }

    public async Task<OrderSyncItemResult> SyncOrderAsync(
        DidarOrderSyncInput order,
        string source,
        Guid? batchId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        var stopwatch = Stopwatch.StartNew();
        var latest = await _historyRepository.GetLatestByDidarOrderIdAsync(
            order.DidarOrderId,
            cancellationToken).ConfigureAwait(false);

        if (latest?.Status is OrderSyncStatus.Success or OrderSyncStatus.Skipped)
        {
            var skipped = await AddFinalHistoryAsync(
                order,
                OrderSyncStatus.Skipped,
                latest.SepidarOrderId,
                latest.SepidarInvoiceId,
                latest.SepidarCustomerId,
                customerCreated: false,
                requestPayload: null,
                responsePayload: "Order already reached a final successful state.",
                errorMessage: null,
                errorStackTrace: null,
                source,
                batchId,
                stopwatch.ElapsedMilliseconds,
                cancellationToken).ConfigureAwait(false);

            return ToItemResult(skipped);
        }

        if (await _historyRepository.HasBeenSyncedAsync(order.DidarOrderId, cancellationToken).ConfigureAwait(false))
        {
            var skipped = await AddFinalHistoryAsync(
                order,
                OrderSyncStatus.Skipped,
                latest?.SepidarOrderId,
                latest?.SepidarInvoiceId,
                latest?.SepidarCustomerId,
                customerCreated: false,
                requestPayload: null,
                responsePayload: "Order already synced successfully. Skipped.",
                errorMessage: null,
                errorStackTrace: null,
                source,
                batchId,
                stopwatch.ElapsedMilliseconds,
                cancellationToken).ConfigureAwait(false);

            return ToItemResult(skipped);
        }

        var entry = await AddProcessingHistoryAsync(order, latest, source, batchId, cancellationToken).ConfigureAwait(false);

        try
        {
            var result = await _orderDispatcher.CreateOrderAsync(order, cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            entry = await _historyRepository.UpdateAsync(entry with
            {
                Status = OrderSyncStatus.Success,
                SepidarOrderId = result.SepidarOrderId,
                SepidarInvoiceId = result.SepidarInvoiceId,
                SepidarCustomerId = result.SepidarCustomerId,
                CustomerCreated = result.CustomerCreated,
                RequestPayload = result.RequestPayload,
                ResponsePayload = result.ResponsePayload,
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds,
                CompletedAt = DateTimeOffset.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            return ToItemResult(entry);
        }
        catch (SepidarOrderDispatchMappingException ex)
        {
            stopwatch.Stop();
            entry = await _historyRepository.UpdateAsync(entry with
            {
                Status = OrderSyncStatus.NotMapped,
                ErrorMessage = $"{ex.Code}: {ex.Message}",
                ErrorStackTrace = StoreStackTrace(ex),
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds,
                CompletedAt = DateTimeOffset.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            return ToItemResult(entry);
        }
        catch (SepidarOrderDispatchFailedException ex)
        {
            stopwatch.Stop();
            var status = IsMappingFailure(ex) ? OrderSyncStatus.NotMapped : OrderSyncStatus.Failed;
            entry = await _historyRepository.UpdateAsync(entry with
            {
                Status = status,
                RequestPayload = ex.RequestPayload,
                ResponsePayload = ex.ResponsePayload,
                ErrorMessage = ex.Message,
                ErrorStackTrace = StoreStackTrace(ex),
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds,
                CompletedAt = DateTimeOffset.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            _logger.LogError(ex, "Didar order sync failed for order {DidarOrderId} with OrderService status {StatusCode}.", order.DidarOrderId, ex.StatusCode);
            return ToItemResult(entry);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            entry = await _historyRepository.UpdateAsync(entry with
            {
                Status = OrderSyncStatus.Failed,
                ErrorMessage = ex.Message,
                ErrorStackTrace = StoreStackTrace(ex),
                ProcessingDurationMs = stopwatch.ElapsedMilliseconds,
                CompletedAt = DateTimeOffset.UtcNow
            }, cancellationToken).ConfigureAwait(false);

            _logger.LogError(ex, "Didar order sync failed for order {DidarOrderId}.", order.DidarOrderId);
            return ToItemResult(entry);
        }
    }

    public async Task<OrderSyncItemResult?> SyncOrderByDidarOrderIdAsync(
        string didarOrderId,
        string source,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(didarOrderId))
        {
            return null;
        }

        if (!await ProductSyncGatePassedAsync(cancellationToken).ConfigureAwait(false))
        {
            _logger.LogInformation("Manual Didar order sync is waiting for a completed active product snapshot.");
            return null;
        }

        var orders = await _orderSource.FetchOrdersByIdsAsync([didarOrderId], cancellationToken).ConfigureAwait(false);
        var order = orders.FirstOrDefault();
        return order is null
            ? null
            : await SyncOrderAsync(order, source, Guid.NewGuid(), cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> ProductSyncGatePassedAsync(CancellationToken cancellationToken)
    {
        if (!_syncOptions.OrderSync.RequireActiveProductSnapshot)
        {
            return true;
        }

        return await _productSyncHistoryRepository.HasCompletedInitialSyncAsync(cancellationToken).ConfigureAwait(false);
    }

    private Task<OrderSyncHistory> AddProcessingHistoryAsync(
        DidarOrderSyncInput order,
        OrderSyncHistory? latest,
        string source,
        Guid? batchId,
        CancellationToken cancellationToken)
    {
        var retryCount = Math.Max(_syncOptions.OrderSync.RetryCount, 1);
        var attempt = latest?.Status is OrderSyncStatus.Failed or OrderSyncStatus.NotMapped or OrderSyncStatus.Processing
            ? Math.Min(latest.Attempt + 1, retryCount)
            : 1;

        return _historyRepository.AddAsync(new OrderSyncHistory
        {
            DidarOrderId = order.DidarOrderId,
            OrderNumber = order.OrderNumber,
            DidarStatus = order.Status,
            Status = OrderSyncStatus.Processing,
            ItemCount = order.Items.Count,
            TotalAmount = order.TotalAmount,
            Currency = order.Currency,
            Attempt = attempt,
            MaxAttempts = retryCount,
            RequestPayload = _syncOptions.OrderSync.StoreRequestPayload ? order.RawPayload : null,
            BatchId = batchId,
            Source = source
        }, cancellationToken);
    }

    private Task<OrderSyncHistory> AddFinalHistoryAsync(
        DidarOrderSyncInput order,
        OrderSyncStatus status,
        string? sepidarOrderId,
        string? sepidarInvoiceId,
        string? sepidarCustomerId,
        bool customerCreated,
        string? requestPayload,
        string? responsePayload,
        string? errorMessage,
        string? errorStackTrace,
        string source,
        Guid? batchId,
        long elapsedMilliseconds,
        CancellationToken cancellationToken)
    {
        return _historyRepository.AddAsync(new OrderSyncHistory
        {
            DidarOrderId = order.DidarOrderId,
            OrderNumber = order.OrderNumber,
            DidarStatus = order.Status,
            Status = status,
            SepidarOrderId = sepidarOrderId,
            SepidarInvoiceId = sepidarInvoiceId,
            SepidarCustomerId = sepidarCustomerId,
            CustomerCreated = customerCreated,
            ItemCount = order.Items.Count,
            TotalAmount = order.TotalAmount,
            Currency = order.Currency,
            Attempt = 1,
            MaxAttempts = Math.Max(_syncOptions.OrderSync.RetryCount, 1),
            RequestPayload = requestPayload,
            ResponsePayload = responsePayload,
            ErrorMessage = errorMessage,
            ErrorStackTrace = errorStackTrace,
            ProcessingDurationMs = elapsedMilliseconds,
            CompletedAt = DateTimeOffset.UtcNow,
            BatchId = batchId,
            Source = source
        }, cancellationToken);
    }

    private string? StoreStackTrace(Exception exception)
    {
        return _syncOptions.OrderSync.StoreStackTraces ? exception.ToString() : null;
    }

    private static bool IsMappingFailure(SepidarOrderDispatchFailedException exception)
    {
        if (exception.StatusCode != StatusCodes.Status400BadRequest)
        {
            return false;
        }

        var errorCode = ExtractErrorCode(exception.ResponsePayload);
        return errorCode is null || errorCode.StartsWith("Invalid", StringComparison.OrdinalIgnoreCase) ||
            errorCode is "EmptyOrder" or "EmptyOrderItems" or "OrderItemPriceMissing";
    }

    private static string? ExtractErrorCode(string? responsePayload)
    {
        if (string.IsNullOrWhiteSpace(responsePayload))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(responsePayload);
            return doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("errorCode", out var property) &&
                property.ValueKind == JsonValueKind.String
                    ? property.GetString()
                    : null;
        }
        catch
        {
            return null;
        }
    }

    private static OrderSyncItemResult ToItemResult(OrderSyncHistory history)
    {
        return new OrderSyncItemResult(
            history.DidarOrderId,
            history.OrderNumber,
            history.Status.ToString(),
            history.SepidarOrderId,
            history.SepidarInvoiceId,
            history.ErrorMessage);
    }

    private sealed class OrderSyncRunAccumulator(Guid batchId)
    {
        private int _success;
        private int _failed;
        private int _skipped;
        private int _notMapped;
        private int _processed;

        public void Add(OrderSyncItemResult result)
        {
            _processed++;
            switch (result.Status)
            {
                case nameof(OrderSyncStatus.Success):
                    _success++;
                    break;
                case nameof(OrderSyncStatus.Failed):
                    _failed++;
                    break;
                case nameof(OrderSyncStatus.Skipped):
                    _skipped++;
                    break;
                case nameof(OrderSyncStatus.NotMapped):
                    _notMapped++;
                    break;
            }
        }

        public OrderSyncRunResult ToResult() => new(batchId, _success, _failed, _skipped, _notMapped, _processed);
    }
}
