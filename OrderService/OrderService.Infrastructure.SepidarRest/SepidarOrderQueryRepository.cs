using BusinessIdExtension.Core;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.Cache;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace OrderService.Infrastructure.Sepidar;

internal sealed class SepidarOrderQueryRepository : IOrderQueryRepository
{
    private readonly OrderDataCache _cache;
    private readonly ILogger<SepidarOrderQueryRepository> _logger;

    public SepidarOrderQueryRepository(OrderDataCache cache, ILogger<SepidarOrderQueryRepository> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public Task RefreshAsync(CancellationToken cancellationToken)
        => _cache.RefreshOrdersAsync(cancellationToken);

    public async Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        // First check cache for the order
        var all = await _cache.GetOrdersAsync(cancellationToken).ConfigureAwait(false);
        var cached = all.FirstOrDefault(o => string.Equals(o.Id, id, StringComparison.OrdinalIgnoreCase));
        
        if (cached is null)
        {
            var directProviderId = BusinessIdGenerator.TryGetProviderId(
                ProviderNames.Sepidar,
                SepidarEntityNames.Quotation,
                id);

            return directProviderId.HasValue
                ? await _cache.GetOrderByProviderIdAsync(directProviderId.Value, cancellationToken).ConfigureAwait(false)
                : null;
        }

        // If cached order has items, return it directly
        if (cached.Items.Count > 0)
        {
            return cached;
        }

        // Otherwise fetch from API to get items
        var providerId = BusinessIdGenerator.TryGetProviderId(
            ProviderNames.Sepidar,
            SepidarEntityNames.Quotation,
            id);

        if (!providerId.HasValue)
        {
            return cached; // Return cached version without items
        }

        try
        {
            return await _cache.GetOrderByProviderIdAsync(providerId.Value, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch order {Id} with items, returning cached version", id);
            return cached;
        }
    }

    public async Task<(IReadOnlyCollection<Order> Items, int TotalCount)> GetPagedAsync(
        string? customerId,
        OrderStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var all = await _cache.GetCachedOrdersAsync(cancellationToken).ConfigureAwait(false);
        if (all.Count == 0)
        {
            all = await _cache.GetOrdersAsync(cancellationToken).ConfigureAwait(false);
        }
        var query = all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(customerId))
        {
            query = query.Where(o => string.Equals(o.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
        }

        if (status.HasValue)
        {
            query = query.Where(o => o.Closed == (status == OrderStatus.Confirmed));
        }

        var filtered = DeduplicateOrders(query);
        if (filtered.Count == 0 && !string.IsNullOrWhiteSpace(customerId) && all.Count > 0)
        {
            all = await _cache.GetOrdersAsync(cancellationToken).ConfigureAwait(false);
            query = all.AsEnumerable()
                .Where(o => string.Equals(o.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));

            if (status.HasValue)
            {
                query = query.Where(o => o.Closed == (status == OrderStatus.Confirmed));
            }

            filtered = DeduplicateOrders(query);
        }

        var total = filtered.Count;
        var pagedItems = filtered
            .OrderByDescending(o => o.Date ?? DateTime.MinValue)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToArray();

        // Note: Items are not included in list cache.
        // Use GetByIdAsync to fetch order with items.
        return (pagedItems, total);
    }

    private static List<Order> DeduplicateOrders(IEnumerable<Order> source)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<Order>();

        foreach (var order in source
            .OrderByDescending(o => o.Date ?? DateTime.MinValue)
            .ThenByDescending(o => o.Number ?? 0))
        {
            var identity = string.IsNullOrWhiteSpace(order.Id)
                ? $"__missing-id__:{order.Number}:{order.Date?.Ticks ?? 0}:{result.Count}"
                : order.Id;

            if (!seen.Add(identity))
            {
                continue;
            }

            result.Add(order);
        }

        return result;
    }
}
