using CacheExtension.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Sepidar;

namespace OrderService.Infrastructure.SepidarRest.AsyncSync;

internal sealed class OrderSepidarSyncWorker : BackgroundService
{
    private readonly IOrderSepidarSyncQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OrderSepidarSyncOptions _options;
    private readonly ILogger<OrderSepidarSyncWorker> _logger;

    public OrderSepidarSyncWorker(
        IOrderSepidarSyncQueue queue,
        IServiceScopeFactory scopeFactory,
        IOptions<OrderSepidarSyncOptions> options,
        ILogger<OrderSepidarSyncWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            OrderSepidarSyncRequest request;
            try
            {
                request = await _queue.DequeueAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            await ProcessAsync(request, stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task ProcessAsync(OrderSepidarSyncRequest request, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var remoteRepository = scope.ServiceProvider.GetRequiredService<SepidarOrderRepository>();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();

        var localOrder = await cache.GetAsync<Order>(OrderSyncCacheKeys.Order(request.LocalOrderId), stoppingToken)
            .ConfigureAwait(false);
        if (localOrder is null)
        {
            _logger.LogWarning(
                "Sepidar sync skipped because local order {OrderId} is no longer cached",
                request.LocalOrderId);
            return;
        }

        if (string.Equals(localOrder.SepidarSyncStatus, OrderSyncStatuses.Synced, StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(localOrder.ProviderOrderId))
        {
            return;
        }

        try
        {
            var providerOrder = await remoteRepository.CreateAsync(
                request.BusinessReferenceId,
                request.CustomerId,
                request.CurrencyId,
                request.SaleTypeId,
                request.StockId,
                request.AddressId,
                request.DeliveryMethod,
                request.PaymentMethod,
                request.TotalAmount,
                request.Items,
                stoppingToken).ConfigureAwait(false);

            localOrder.ProviderOrderId = providerOrder.Id;
            localOrder.SepidarSyncStatus = OrderSyncStatuses.Synced;
            localOrder.SepidarSyncError = null;
            localOrder.Number = providerOrder.Number;
            localOrder.Date = providerOrder.Date;
            localOrder.Closed = providerOrder.Closed;
            localOrder.Description = providerOrder.Description ?? localOrder.Description;

            await cache.SetAsync(
                OrderSyncCacheKeys.Order(localOrder.Id),
                localOrder,
                _options.CacheTtl,
                stoppingToken).ConfigureAwait(false);
            await cache.SetAsync(
                OrderSyncCacheKeys.ProviderOrder(providerOrder.Id),
                localOrder.Id,
                _options.CacheTtl,
                stoppingToken).ConfigureAwait(false);
            await cache.RemoveAsync(OrderSyncCacheKeys.Request(localOrder.Id), stoppingToken).ConfigureAwait(false);
            await cache.RemoveAsync(OrderSyncCacheKeys.Lease(localOrder.Id), stoppingToken).ConfigureAwait(false);

            _logger.LogInformation(
                "Sepidar quotation sync completed for local order {OrderId}; provider order {ProviderOrderId}",
                localOrder.Id,
                providerOrder.Id);
        }
        catch (Exception ex) when (request.Attempt < _options.MaxAttempts && !stoppingToken.IsCancellationRequested)
        {
            localOrder.SepidarSyncStatus = OrderSyncStatuses.Pending;
            localOrder.SepidarSyncError = ex.Message;
            await cache.SetAsync(
                OrderSyncCacheKeys.Order(localOrder.Id),
                localOrder,
                _options.CacheTtl,
                stoppingToken).ConfigureAwait(false);

            _logger.LogWarning(
                ex,
                "Sepidar quotation sync attempt {Attempt}/{MaxAttempts} failed for local order {OrderId}; retrying",
                request.Attempt,
                _options.MaxAttempts,
                request.LocalOrderId);

            await Task.Delay(_options.RetryDelay, stoppingToken).ConfigureAwait(false);
            await _queue.EnqueueAsync(request with { Attempt = request.Attempt + 1 }, stoppingToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            localOrder.SepidarSyncStatus = OrderSyncStatuses.Failed;
            localOrder.SepidarSyncError = ex.Message;
            await cache.SetAsync(
                OrderSyncCacheKeys.Order(localOrder.Id),
                localOrder,
                _options.CacheTtl,
                CancellationToken.None).ConfigureAwait(false);
            await cache.RemoveAsync(OrderSyncCacheKeys.Lease(localOrder.Id), CancellationToken.None).ConfigureAwait(false);

            _logger.LogError(
                ex,
                "Sepidar quotation sync failed permanently for local order {OrderId} after {Attempt} attempts",
                request.LocalOrderId,
                request.Attempt);
        }
    }
}
