using System.Text.Json;
using BusinessIdExtension.Abstractions;
using BusinessIdExtension.Core;
using CacheExtension.Abstractions;
using ErrorHandling.Core.Exceptions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Sepidar;
using OrderService.Infrastructure.Sepidar.Options;
using ProviderPolicyExtension.Core.EntityNames;
using OrderService.Infrastructure.Sepidar.Models;

namespace OrderService.Infrastructure.Cache;

internal sealed class OrderDataCache
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    
    private readonly ICacheSnapshotService _snapshotCache;
    private readonly ICacheService _cache;
    private readonly SepidarClient _client;
    private readonly ILogger<OrderDataCache> _logger;
    private readonly IBusinessIdEncoder _bid;
    private readonly TimeSpan _ordersTtl;
    private readonly TimeSpan _ordersSnapshotTtl;

    public OrderDataCache(
        ICacheSnapshotService snapshotCache,
        ICacheService cache,
        SepidarClient client,
        IOptions<SepidarOptions> options,
        IBusinessIdEncoder bid,
        ILogger<OrderDataCache> logger)
    {
        _snapshotCache = snapshotCache;
        _cache = cache;
        _client = client;
        _logger = logger;
        _bid = bid;

        var cacheOptions = options.Value.Cache ?? new SepidarCacheOptions();
        var ttlMinutes = Math.Max(cacheOptions.OrdersMinutes, 1);
        var snapshotTtlMinutes = Math.Max(
            Math.Max(cacheOptions.OrdersSnapshotMinutes, cacheOptions.OrdersMinutes),
            1);
        _ordersTtl = TimeSpan.FromMinutes(ttlMinutes);
        _ordersSnapshotTtl = TimeSpan.FromMinutes(snapshotTtlMinutes);
    }

    public Task<IReadOnlyCollection<Order>> GetOrdersAsync(CancellationToken cancellationToken)
        => _snapshotCache.GetOrFetchAsync(BuildOrdersSnapshotRequest(), cancellationToken);

    public async Task<IReadOnlyCollection<Order>> GetCachedOrdersAsync(CancellationToken cancellationToken)
    {
        var cached = await _cache.GetAsync<IReadOnlyCollection<Order>>(OrderCacheKeys.Orders, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            return cached;
        }

        var snapshot = await _cache.GetAsync<IReadOnlyCollection<Order>>(OrderCacheKeys.OrdersSnapshot, cancellationToken).ConfigureAwait(false);
        if (snapshot is not null)
        {
            _logger.LogDebug("Using snapshot cache for orders (primary cache empty)");
            return snapshot;
        }

        _logger.LogDebug("No cached orders available (neither primary nor snapshot)");
        return Array.Empty<Order>();
    }

    public async Task RefreshOrdersAsync(CancellationToken cancellationToken)
    {
        try
        {
            var orders = await _snapshotCache.RefreshAsync(BuildOrdersSnapshotRequest(), cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Order cache refreshed with {Count} entries", orders.Count);
        }
        catch (ExternalServiceException ex)
        {
            _logger.LogWarning(ex, "Skipping orders cache refresh; serving snapshot");
        }
    }

    public async Task SetClosedStateAsync(
        IReadOnlyCollection<string> orderIds,
        bool closed,
        CancellationToken cancellationToken)
    {
        var ids = orderIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (ids.Count == 0)
        {
            return;
        }

        var orders = await GetCachedOrdersAsync(cancellationToken).ConfigureAwait(false);
        if (orders.Count == 0)
        {
            return;
        }

        var matched = false;
        foreach (var order in orders.Where(order => ids.Contains(order.Id)))
        {
            order.Closed = closed;
            matched = true;
        }

        if (!matched)
        {
            return;
        }

        await _cache.SetAsync(OrderCacheKeys.Orders, orders, _ordersTtl, cancellationToken).ConfigureAwait(false);
        await _cache.SetAsync(
            OrderCacheKeys.OrdersSnapshot,
            orders,
            _ordersSnapshotTtl,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Fetches a single order directly from Sepidar API (bypassing list cache).
    /// This method provides complete order data including Items.
    /// Similar to CustomerService.GetCustomerByProviderIdAsync pattern.
    /// </summary>
    public async Task<Order?> GetOrderByProviderIdAsync(int providerId, CancellationToken cancellationToken)
    {
        string? raw = null;
        try
        {
            raw = await _client.GetAsync($"/v1/api/Quotations/{providerId}", cancellationToken: cancellationToken).ConfigureAwait(false);
            var model = JsonSerializer.Deserialize<SepidarQuotationModel>(raw, JsonOptions);
            
            if (model is null)
            {
                return null;
            }

            return MapQuotation(model);
        }
        catch (HttpRequestFailedException httpEx)
        {
            _logger.LogError(httpEx, "Failed to fetch order {OrderId} from Sepidar. Payload: {Snippet}", providerId, Slice(raw ?? httpEx.ResponseBody));
            throw new ExternalServiceException($"Failed to fetch order {providerId} from Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch order {OrderId} from Sepidar. Payload: {Snippet}", providerId, Slice(raw));
            throw new ExternalServiceException($"Failed to fetch order {providerId} from Sepidar.", innerException: ex);
        }
    }

    private SnapshotCacheRequest<IReadOnlyCollection<Order>> BuildOrdersSnapshotRequest()
        => new()
        {
            PrimaryKey = OrderCacheKeys.Orders,
            SnapshotKey = OrderCacheKeys.OrdersSnapshot,
            PrimaryTtl = _ordersTtl,
            SnapshotTtl = _ordersSnapshotTtl,
            ResourceName = "orders",
            Fetch = FetchOrdersAsync
        };

    /// <summary>
    /// Fetches list of orders from Sepidar.
    /// Note: List API does not return order items. Items are fetched on-demand via GetOrderByProviderIdAsync.
    /// </summary>
    private async Task<IReadOnlyCollection<Order>> FetchOrdersAsync(CancellationToken cancellationToken)
    {
        string? raw = null;
        try
        {
            raw = await _client.GetAsync("/v1/api/Quotations", cancellationToken: cancellationToken).ConfigureAwait(false);
            var models = JsonSerializer.Deserialize<List<SepidarQuotationModel>>(raw, JsonOptions) 
                ?? new List<SepidarQuotationModel>();

            _logger.LogInformation("Fetched {Count} orders from Sepidar", models.Count);

            return models.Select(MapQuotation).ToArray();
        }
        catch (HttpRequestFailedException httpEx)
        {
            _logger.LogError(httpEx, "Failed to fetch orders from Sepidar. Payload: {Snippet}", Slice(raw ?? httpEx.ResponseBody));
            throw new ExternalServiceException("Failed to fetch orders from Sepidar.", innerException: httpEx);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch orders from Sepidar. Payload: {Snippet}", Slice(raw));
            throw new ExternalServiceException("Failed to fetch orders from Sepidar.", innerException: ex);
        }
    }

    private Order MapQuotation(SepidarQuotationModel model)
    {
        var items = model.Items?.Select(MapQuotationItem).ToArray() ?? Array.Empty<OrderItem>();
        var id = _bid.ToBusinessId(SepidarEntityNames.Quotation, model.Id);
        return new Order
        {
            Id = id,
            Number = model.Number,
            Date = model.Date,
            Closed = model.Closed ?? false,
            CurrencyId = model.CurrencyRef.ToBusinessId(_bid, SepidarEntityNames.Currency),
            CustomerId = model.CustomerRef.ToBusinessId(_bid, SepidarEntityNames.Customer),
            AddressId = model.AddressRef.ToBusinessId(_bid, SepidarEntityNames.Address),
            SaleTypeId = model.SaleTypeRef.ToBusinessId(_bid, SepidarEntityNames.SaleType),
            DiscountOnCustomer = model.DiscountOnCustomer,
            Price = model.Price,
            Discount = model.Discount,
            Tax = model.Tax,
            Duty = model.Duty,
            Addition = model.Addition,
            NetPrice = model.NetPrice,
            Description = model.Description,
            ExpirationDate = model.ExpirationDate,
            Items = items
        };
    }

    private OrderItem MapQuotationItem(SepidarQuotationItemModel item)
    {
        var id = item.QuotationItemID.HasValue
            ? _bid.ToBusinessId(SepidarEntityNames.QuotationItem, item.QuotationItemID.Value)
            : Guid.NewGuid().ToString();

        return new OrderItem
        {
            Id = id,
            RowId = item.RowID,
            ItemId = item.ItemRef.ToBusinessId(_bid, SepidarEntityNames.Item),
            ItemTitle = item.ItemTitle,
            TracingId = item.TracingRef.ToBusinessId(_bid, SepidarEntityNames.Tracing),
            StockId = item.StockRef.ToBusinessId(_bid, SepidarEntityNames.Stock),
            Quantity = item.Quantity ?? 0,
            SecondaryQuantity = item.SecondaryQuantity,
            Fee = item.Fee ?? 0,
            Price = item.Price ?? 0,
            Discount = item.Discount ?? 0,
            Tax = item.Tax,
            Duty = item.Duty,
            Addition = item.Addition,
            NetPrice = item.NetPrice ?? 0,
            DiscountParentRef = item.DiscountParentRef,
            DiscountInvoiceItemRef = item.DiscountParentRef,
            ProductPackRef = null
        };
    }

    private static string Slice(string? value, int maxLength = 512)
        => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : (value.Length <= maxLength ? value : value[..maxLength]);
}
