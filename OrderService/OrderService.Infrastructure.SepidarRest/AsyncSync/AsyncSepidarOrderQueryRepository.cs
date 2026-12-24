using CacheExtension.Abstractions;
using Microsoft.Extensions.Options;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.Sepidar;

namespace OrderService.Infrastructure.SepidarRest.AsyncSync;

internal sealed class AsyncSepidarOrderQueryRepository : IOrderQueryRepository
{
    private readonly ICacheService _cache;
    private readonly SepidarOrderQueryRepository _remoteQueryRepository;
    private readonly OrderSepidarSyncOptions _options;

    public AsyncSepidarOrderQueryRepository(
        ICacheService cache,
        SepidarOrderQueryRepository remoteQueryRepository,
        IOptions<OrderSepidarSyncOptions> options)
    {
        _cache = cache;
        _remoteQueryRepository = remoteQueryRepository;
        _options = options.Value;
    }

    public Task RefreshAsync(CancellationToken cancellationToken)
        => _remoteQueryRepository.RefreshAsync(cancellationToken);

    public async Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var local = await _cache.GetAsync<Order>(OrderSyncCacheKeys.Order(id), cancellationToken)
            .ConfigureAwait(false);
        if (local is not null)
        {
            return local;
        }

        return await _remoteQueryRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
    }

    public Task<(IReadOnlyCollection<Order> Items, int TotalCount)> GetPagedAsync(
        string? customerId,
        OrderStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
        => GetPagedWithLocalOrdersAsync(customerId, status, pageNumber, pageSize, cancellationToken);

    private async Task<(IReadOnlyCollection<Order> Items, int TotalCount)> GetPagedWithLocalOrdersAsync(
        string? customerId,
        OrderStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var remoteReadSize = Math.Max(pageNumber, 1) * pageSize;
        var (remoteItems, remoteTotal) = await _remoteQueryRepository
            .GetPagedAsync(customerId, status, pageNumber: 1, pageSize: remoteReadSize, cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(customerId))
        {
            return (remoteItems, remoteTotal);
        }

        var localItems = await GetLocalCustomerOrdersAsync(customerId, cancellationToken)
            .ConfigureAwait(false);
        if (localItems.Count == 0)
        {
            return (remoteItems, remoteTotal);
        }

        await ReconcileLocalClosedStatesAsync(localItems, remoteItems, cancellationToken).ConfigureAwait(false);

        var filteredLocalItems = ApplyStatusFilter(localItems, status).ToArray();

        var merged = Deduplicate(filteredLocalItems.Concat(remoteItems))
            .OrderByDescending(o => o.Date ?? DateTime.MinValue)
            .ThenByDescending(o => o.Number ?? 0)
            .ToArray();
        var remoteIds = remoteItems
            .Select(o => o.Id)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var localOnlyCount = filteredLocalItems.Count(o =>
            string.IsNullOrWhiteSpace(o.ProviderOrderId) ||
            !remoteIds.Contains(o.ProviderOrderId));

        return (
            merged
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToArray(),
            remoteTotal + localOnlyCount);
    }

    private async Task ReconcileLocalClosedStatesAsync(
        IReadOnlyCollection<Order> localItems,
        IReadOnlyCollection<Order> remoteItems,
        CancellationToken cancellationToken)
    {
        var remoteById = remoteItems
            .Where(order => !string.IsNullOrWhiteSpace(order.Id))
            .ToDictionary(order => order.Id, StringComparer.OrdinalIgnoreCase);

        foreach (var local in localItems)
        {
            if (string.IsNullOrWhiteSpace(local.ProviderOrderId))
            {
                continue;
            }

            await _cache.SetAsync(
                OrderSyncCacheKeys.ProviderOrder(local.ProviderOrderId),
                local.Id,
                _options.CacheTtl,
                cancellationToken).ConfigureAwait(false);

            if (!remoteById.TryGetValue(local.ProviderOrderId, out var remote))
            {
                remote = await _remoteQueryRepository.GetByIdAsync(local.ProviderOrderId, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (remote is null || local.Closed == remote.Closed)
            {
                continue;
            }

            local.Closed = remote.Closed;
            await _cache.SetAsync(
                OrderSyncCacheKeys.Order(local.Id),
                local,
                _options.CacheTtl,
                cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<IReadOnlyCollection<Order>> GetLocalCustomerOrdersAsync(
        string customerId,
        CancellationToken cancellationToken)
    {
        var orderIds = await _cache.GetAsync<string[]>(
            OrderSyncCacheKeys.CustomerOrders(customerId),
            cancellationToken).ConfigureAwait(false);
        if (orderIds is null || orderIds.Length == 0)
        {
            return Array.Empty<Order>();
        }

        var orders = new List<Order>();
        foreach (var orderId in orderIds)
        {
            var order = await _cache.GetAsync<Order>(OrderSyncCacheKeys.Order(orderId), cancellationToken)
                .ConfigureAwait(false);
            if (order is null ||
                !string.Equals(order.CustomerId, customerId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            orders.Add(order);
        }

        return orders;
    }

    private static IEnumerable<Order> ApplyStatusFilter(IEnumerable<Order> orders, OrderStatus? status)
    {
        if (!status.HasValue)
        {
            return orders;
        }

        var closed = status == OrderStatus.Confirmed;
        return orders.Where(order => order.Closed == closed);
    }

    private static List<Order> Deduplicate(IEnumerable<Order> source)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<Order>();

        foreach (var order in source)
        {
            var identity = string.IsNullOrWhiteSpace(order.ProviderOrderId)
                ? order.Id
                : order.ProviderOrderId;

            if (seen.Add(identity))
            {
                result.Add(order);
            }
        }

        return result;
    }
}
