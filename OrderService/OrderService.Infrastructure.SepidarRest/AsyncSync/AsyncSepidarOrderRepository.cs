using CacheExtension.Abstractions;
using ErrorHandling.Core.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.Cache;
using OrderService.Infrastructure.Sepidar;

namespace OrderService.Infrastructure.SepidarRest.AsyncSync;

internal sealed class AsyncSepidarOrderRepository : IOrderRepository
{
    private readonly SepidarOrderRepository _remoteRepository;
    private readonly OrderDataCache _providerCache;
    private readonly ICacheService _cache;
    private readonly IOrderSepidarSyncQueue _queue;
    private readonly OrderSepidarSyncOptions _options;
    private readonly ILogger<AsyncSepidarOrderRepository> _logger;
    private static readonly TimeSpan SyncLeaseTtl = TimeSpan.FromSeconds(75);

    public AsyncSepidarOrderRepository(
        SepidarOrderRepository remoteRepository,
        OrderDataCache providerCache,
        ICacheService cache,
        IOrderSepidarSyncQueue queue,
        IOptions<OrderSepidarSyncOptions> options,
        ILogger<AsyncSepidarOrderRepository> logger)
    {
        _remoteRepository = remoteRepository;
        _providerCache = providerCache;
        _cache = cache;
        _queue = queue;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Order> CreateAsync(
        Guid? businessReferenceId,
        string? customerId,
        string? currencyId,
        string? saleTypeId,
        string? stockId,
        string? addressId,
        DeliveryMethod? deliveryMethod,
        PaymentMethod? paymentMethod,
        double totalAmount,
        IReadOnlyCollection<OrderItem> items,
        CancellationToken cancellationToken,
        // Roadmap Feature 4 param, deliberately unused here - see
        // SepidarOrderProvider's CreateAsync for why (this path is also
        // Nikplus's own marketplace, never a WooCommerce sync destination;
        // no conflict with InvoiceService's POS parsing, which reads the
        // separate Invoice document, not this Quotation's Description).
        string? description = null)
    {
        if (!_options.Enabled)
        {
            return await _remoteRepository.CreateAsync(
                businessReferenceId,
                customerId,
                currencyId,
                saleTypeId,
                stockId,
                addressId,
                deliveryMethod,
                paymentMethod,
                totalAmount,
                items,
                cancellationToken).ConfigureAwait(false);
        }

        if (businessReferenceId.HasValue)
        {
            var cachedOrderId = await _cache.GetAsync<string>(
                OrderSyncCacheKeys.Basket(businessReferenceId.Value),
                cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(cachedOrderId))
            {
                var cachedOrder = await GetAsync(cachedOrderId, cancellationToken).ConfigureAwait(false);
                if (cachedOrder is not null)
                {
                    _logger.LogInformation(
                        "Returning cached async Sepidar order {OrderId} for business reference {BusinessReferenceId}",
                        cachedOrder.Id,
                        businessReferenceId.Value);
                    return cachedOrder;
                }
            }
        }

        var localOrder = CreateLocalOrder(
            businessReferenceId,
            customerId,
            currencyId,
            saleTypeId,
            addressId,
            deliveryMethod,
            paymentMethod,
            totalAmount,
            items);

        await CacheOrderAsync(localOrder, cancellationToken).ConfigureAwait(false);
        await AddCustomerOrderIndexAsync(localOrder, cancellationToken).ConfigureAwait(false);
        if (businessReferenceId.HasValue)
        {
            await _cache.SetAsync(
                OrderSyncCacheKeys.Basket(businessReferenceId.Value),
                localOrder.Id,
                _options.CacheTtl,
                cancellationToken).ConfigureAwait(false);
        }

        var syncRequest = new OrderSepidarSyncRequest(
            localOrder.Id,
            businessReferenceId,
            customerId,
            currencyId,
            saleTypeId,
            stockId,
            addressId,
            deliveryMethod,
            paymentMethod,
            totalAmount,
            items);
        await _cache.SetAsync(
            OrderSyncCacheKeys.Request(localOrder.Id),
            syncRequest,
            _options.CacheTtl,
            cancellationToken).ConfigureAwait(false);
        await _cache.TrySetAsync(
            OrderSyncCacheKeys.Lease(localOrder.Id),
            true,
            SyncLeaseTtl,
            cancellationToken).ConfigureAwait(false);
        await _queue.EnqueueAsync(syncRequest, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Created local order {OrderId} and queued Sepidar quotation sync for business reference {BusinessReferenceId}",
            localOrder.Id,
            businessReferenceId);

        return localOrder;
    }

    public async Task<Order?> GetAsync(string id, CancellationToken cancellationToken)
    {
        var local = await _cache.GetAsync<Order>(OrderSyncCacheKeys.Order(id), cancellationToken)
            .ConfigureAwait(false);
        if (local is not null)
        {
            await RequeuePendingSyncIfNeededAsync(local, cancellationToken).ConfigureAwait(false);
            return local;
        }

        return await _remoteRepository.GetAsync(id, cancellationToken).ConfigureAwait(false);
    }

    public Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken)
        => GetAsync(id, cancellationToken);

    public async Task UpdateAsync(Order order, CancellationToken cancellationToken)
    {
        var local = await _cache.GetAsync<Order>(OrderSyncCacheKeys.Order(order.Id), cancellationToken)
            .ConfigureAwait(false);
        if (local is not null)
        {
            local.Status = order.Status;
            local.UpdatedFrom(order);
            await CacheOrderAsync(local, cancellationToken).ConfigureAwait(false);
            return;
        }

        await _remoteRepository.UpdateAsync(order, cancellationToken).ConfigureAwait(false);
    }

    public async Task CloseAsync(Order order, CancellationToken cancellationToken)
    {
        var providerOrder = RequireProviderOrder(order);
        await _remoteRepository.CloseAsync(providerOrder, cancellationToken).ConfigureAwait(false);
        await WriteThroughClosedStateAsync(order, providerOrder.Id, closed: true, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task UnCloseAsync(Order order, CancellationToken cancellationToken)
    {
        var providerOrder = RequireProviderOrder(order);
        await _remoteRepository.UnCloseAsync(providerOrder, cancellationToken).ConfigureAwait(false);
        await WriteThroughClosedStateAsync(order, providerOrder.Id, closed: false, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task CloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken)
    {
        await _remoteRepository.CloseBatchAsync(orders.Select(RequireProviderOrder).ToArray(), cancellationToken)
            .ConfigureAwait(false);
        foreach (var order in orders)
        {
            var providerOrderId = RequireProviderOrder(order).Id;
            await WriteThroughClosedStateAsync(order, providerOrderId, closed: true, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    public async Task UnCloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken)
    {
        await _remoteRepository.UnCloseBatchAsync(orders.Select(RequireProviderOrder).ToArray(), cancellationToken)
            .ConfigureAwait(false);
        foreach (var order in orders)
        {
            var providerOrderId = RequireProviderOrder(order).Id;
            await WriteThroughClosedStateAsync(order, providerOrderId, closed: false, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task WriteThroughClosedStateAsync(
        Order order,
        string providerOrderId,
        bool closed,
        CancellationToken cancellationToken)
    {
        order.Closed = closed;
        if (string.IsNullOrWhiteSpace(order.ProviderOrderId))
        {
            order.ProviderOrderId = providerOrderId;
        }

        var localOrderId = await _cache.GetAsync<string>(
            OrderSyncCacheKeys.ProviderOrder(providerOrderId),
            cancellationToken).ConfigureAwait(false);
        localOrderId = string.IsNullOrWhiteSpace(localOrderId) ? order.Id : localOrderId;

        var localOrder = await _cache.GetAsync<Order>(
            OrderSyncCacheKeys.Order(localOrderId),
            cancellationToken).ConfigureAwait(false);
        if (localOrder is not null)
        {
            localOrder.Closed = closed;
            if (string.IsNullOrWhiteSpace(localOrder.ProviderOrderId))
            {
                localOrder.ProviderOrderId = providerOrderId;
            }
            await CacheOrderAsync(localOrder, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await CacheOrderAsync(order, cancellationToken).ConfigureAwait(false);
        }

        await _cache.SetAsync(
            OrderSyncCacheKeys.ProviderOrder(providerOrderId),
            localOrderId,
            _options.CacheTtl,
            cancellationToken).ConfigureAwait(false);
        await _providerCache.SetClosedStateAsync([providerOrderId], closed, cancellationToken)
            .ConfigureAwait(false);
    }

    private static Order RequireProviderOrder(Order order)
    {
        if (!string.IsNullOrWhiteSpace(order.ProviderOrderId))
        {
            return CloneWithId(order, order.ProviderOrderId);
        }

        if (string.Equals(order.SepidarSyncStatus, OrderSyncStatuses.Pending, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException(
                "Order is waiting for Sepidar quotation sync.",
                "OrderSepidarSyncPending");
        }

        return order;
    }

    internal Task CacheOrderAsync(Order order, CancellationToken cancellationToken)
        => _cache.SetAsync(OrderSyncCacheKeys.Order(order.Id), order, _options.CacheTtl, cancellationToken);

    private async Task AddCustomerOrderIndexAsync(Order order, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(order.CustomerId))
        {
            return;
        }

        var key = OrderSyncCacheKeys.CustomerOrders(order.CustomerId);
        var orderIds = await _cache.GetAsync<string[]>(key, cancellationToken).ConfigureAwait(false)
            ?? Array.Empty<string>();

        if (orderIds.Any(id => string.Equals(id, order.Id, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        await _cache.SetAsync(
            key,
            orderIds.Append(order.Id).ToArray(),
            _options.CacheTtl,
            cancellationToken).ConfigureAwait(false);
    }

    private async Task RequeuePendingSyncIfNeededAsync(Order order, CancellationToken cancellationToken)
    {
        if (!string.Equals(order.SepidarSyncStatus, OrderSyncStatuses.Pending, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(order.ProviderOrderId))
        {
            return;
        }

        var request = await _cache.GetAsync<OrderSepidarSyncRequest>(
            OrderSyncCacheKeys.Request(order.Id),
            cancellationToken).ConfigureAwait(false);
        if (request is not null &&
            await _cache.TrySetAsync(OrderSyncCacheKeys.Lease(order.Id), true, SyncLeaseTtl, cancellationToken).ConfigureAwait(false))
        {
            await _queue.EnqueueAsync(request with { Attempt = 1 }, cancellationToken).ConfigureAwait(false);
        }
    }

    private static Order CreateLocalOrder(
        Guid? businessReferenceId,
        string? customerId,
        string? currencyId,
        string? saleTypeId,
        string? addressId,
        DeliveryMethod? deliveryMethod,
        PaymentMethod? paymentMethod,
        double totalAmount,
        IReadOnlyCollection<OrderItem> items)
    {
        var now = DateTime.UtcNow;
        return new Order
        {
            Id = Guid.NewGuid().ToString(),
            Status = OrderStatus.Pending,
            Date = now,
            Closed = false,
            CurrencyId = currencyId,
            CustomerId = customerId,
            AddressId = addressId,
            SaleTypeId = saleTypeId,
            DeliveryMethod = deliveryMethod,
            PaymentMethod = paymentMethod,
            Price = totalAmount,
            NetPrice = totalAmount,
            Discount = 0,
            Tax = items.Sum(i => i.Tax ?? 0),
            Duty = items.Sum(i => i.Duty ?? 0),
            Addition = items.Sum(i => i.Addition ?? 0),
            Description = businessReferenceId.HasValue ? $"nikplus|reference:{businessReferenceId}" : "nikplus|reference:na",
            ExpirationDate = now.AddDays(30),
            SepidarSyncStatus = OrderSyncStatuses.Pending,
            Items = items.Select(CloneItem).ToArray()
        };
    }

    private static OrderItem CloneItem(OrderItem item)
        => new()
        {
            Id = string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString() : item.Id,
            ItemId = item.ItemId,
            ItemTitle = item.ItemTitle,
            TracingId = item.TracingId,
            StockId = item.StockId,
            SaleTypeId = item.SaleTypeId,
            UnitId = item.UnitId,
            Quantity = item.Quantity,
            SecondaryQuantity = item.SecondaryQuantity,
            Fee = item.Fee,
            Price = item.Price,
            Discount = item.Discount,
            Tax = item.Tax,
            Duty = item.Duty,
            Addition = item.Addition,
            NetPrice = item.NetPrice,
            DiscountParentRef = item.DiscountParentRef,
            DiscountInvoiceItemRef = item.DiscountInvoiceItemRef
        };

    private static Order CloneWithId(Order source, string id)
        => new()
        {
            Id = id,
            UserId = source.UserId,
            Status = source.Status,
            Number = source.Number,
            Date = source.Date,
            Closed = source.Closed,
            CurrencyId = source.CurrencyId,
            CustomerId = source.CustomerId,
            AddressId = source.AddressId,
            SaleTypeId = source.SaleTypeId,
            DeliveryMethod = source.DeliveryMethod,
            PaymentMethod = source.PaymentMethod,
            DiscountOnCustomer = source.DiscountOnCustomer,
            Price = source.Price,
            Discount = source.Discount,
            Tax = source.Tax,
            Duty = source.Duty,
            Addition = source.Addition,
            NetPrice = source.NetPrice,
            Description = source.Description,
            ExpirationDate = source.ExpirationDate,
            ProviderOrderId = source.ProviderOrderId,
            SepidarSyncStatus = source.SepidarSyncStatus,
            SepidarSyncError = source.SepidarSyncError,
            Items = source.Items.Select(CloneItem).ToArray()
        };
}

internal static class OrderSyncOrderExtensions
{
    public static void UpdatedFrom(this Order target, Order source)
    {
        target.Status = source.Status;
        target.Closed = source.Closed;
        target.ProviderOrderId = source.ProviderOrderId ?? target.ProviderOrderId;
        target.SepidarSyncStatus = source.SepidarSyncStatus ?? target.SepidarSyncStatus;
        target.SepidarSyncError = source.SepidarSyncError;
    }
}
