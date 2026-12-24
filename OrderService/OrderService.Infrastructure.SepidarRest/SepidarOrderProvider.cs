using System.Text.Json;
using BusinessIdExtension.Abstractions;
using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using HttpClientRestExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.Cache;
using OrderService.Infrastructure.Sepidar.Models;
using OrderService.Infrastructure.Sepidar.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace OrderService.Infrastructure.Sepidar;

internal sealed class SepidarOrderRepository : IOrderRepository
{
    private const double DefaultRate = 1d;

    private readonly SepidarClient _client;
    private readonly ILogger<SepidarOrderRepository> _logger;
    private readonly OrderDataCache _cache;
    private readonly IBusinessIdEncoder _bid;

    public SepidarOrderRepository(
        SepidarClient client,
        OrderDataCache cache,
        IOptions<SepidarOptions> options,
        IBusinessIdEncoder bid,
        ILogger<SepidarOrderRepository> logger)
    {
        _client = client;
        _cache = cache;
        _bid = bid;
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
        // Roadmap Feature 4 param, deliberately unused here: this path
        // belongs to Nikplus's own online marketplace, never a destination
        // of the WooCommerce sync pipeline, so it never receives this
        // parameter from that source in practice. (Correction, 2026-09-24:
        // an earlier version of this comment worried this would collide
        // with InvoiceService's POS keyword-parsing - it doesn't, since
        // that reads the separate Sepidar Invoice document's own
        // Description, not this Quotation's. Left unused simply because
        // there's no real caller for it here, not to avoid a conflict.)
        string? description = null)
    {
        Console.WriteLine($"[SepidarOrderProvider] Creating quotation for customer {customerId}, total {totalAmount}, items {items.Count}, reference {businessReferenceId}");
        var payload = BuildCreatePayload(businessReferenceId, customerId, currencyId, saleTypeId, addressId, totalAmount, items);
        _logger.LogError("Sepidar payload: {Payload}", JsonSerializer.Serialize(payload));
        string raw = string.Empty;
        try
        {
            Console.WriteLine($"[SepidarOrderProvider] Payload: {JsonSerializer.Serialize(payload)}");
            raw = await _client.PostAsync("/v1/api/Quotations/", payload, cancellationToken).ConfigureAwait(false);
            var model = JsonSerializer.Deserialize<SepidarQuotationModel>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            if (model is null)
            {
                throw new ExternalServiceException("Sepidar returned empty payload for quotation creation.");
            }
            return MapQuotation(model, deliveryMethod, paymentMethod);
        }
        catch (HttpRequestFailedException httpEx)
        {
            _logger.LogError(httpEx, "Failed to create quotation in Sepidar. Payload: {Payload}. Response: {Response}", JsonSerializer.Serialize(payload), httpEx.ResponseBody);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create quotation in Sepidar. Payload: {Snippet}", Slice(raw));
            throw;
        }
    }

    public async Task<Order?> GetAsync(string id, CancellationToken cancellationToken)
    {
        var all = await _cache.GetOrdersAsync(cancellationToken).ConfigureAwait(false);
        return all.FirstOrDefault(o => string.Equals(o.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken)
        => GetAsync(id, cancellationToken);

    public Task UpdateAsync(Order order, CancellationToken cancellationToken)
    {
        // Sepidar Quotation API does not support updating fields like DeliveryMethod/PaymentMethod
        // These fields are local-only and stored only in our Order entity, not synced to Sepidar
        // For actual Sepidar operations, use CloseAsync/UnCloseAsync
        return Task.CompletedTask;
    }

    public async Task CloseAsync(Order order, CancellationToken cancellationToken)
    {
        var id = RequireProviderId(order.Id);
        await _client.PostAsync($"/v1/api/Quotations/{id}/Close/", new { }, cancellationToken).ConfigureAwait(false);
        order.Closed = true;
        await _cache.SetClosedStateAsync([order.Id], closed: true, cancellationToken).ConfigureAwait(false);
    }

    public async Task UnCloseAsync(Order order, CancellationToken cancellationToken)
    {
        var id = RequireProviderId(order.Id);
        await _client.PostAsync($"/v1/api/Quotations/{id}/UnClose/", new { }, cancellationToken).ConfigureAwait(false);
        order.Closed = false;
        await _cache.SetClosedStateAsync([order.Id], closed: false, cancellationToken).ConfigureAwait(false);
    }

    public async Task CloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken)
    {
        var ids = orders.Select(o => RequireProviderId(o.Id)).ToArray();
        await _client.PostAsync("/v1/api/Quotations/Close/Batch", ids, cancellationToken).ConfigureAwait(false);
        foreach (var order in orders)
        {
            order.Closed = true;
        }
        await _cache.SetClosedStateAsync(orders.Select(o => o.Id).ToArray(), closed: true, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task UnCloseBatchAsync(IReadOnlyCollection<Order> orders, CancellationToken cancellationToken)
    {
        var ids = orders.Select(o => RequireProviderId(o.Id)).ToArray();
        await _client.PostAsync("/v1/api/Quotations/UnClose/Batch", ids, cancellationToken).ConfigureAwait(false);
        foreach (var order in orders)
        {
            order.Closed = false;
        }
        await _cache.SetClosedStateAsync(orders.Select(o => o.Id).ToArray(), closed: false, cancellationToken)
            .ConfigureAwait(false);
    }

    private static object BuildCreatePayload(
        Guid? businessReferenceId,
        string? customerId,
        string? currencyId,
        string? saleTypeId,
        string? addressId,
        double totalAmount,
        IReadOnlyCollection<OrderItem> items)
    {
        var effectiveReferenceId = businessReferenceId ?? Guid.NewGuid();
        var currencyRef = RequireProviderRef(currencyId, SepidarEntityNames.Currency, "InvalidCurrencyId");
        var customerRef = RequireProviderRef(customerId, SepidarEntityNames.Customer, "InvalidCustomerId");
        var saleTypeRef = RequireProviderRef(saleTypeId, SepidarEntityNames.SaleType, "InvalidSaleTypeId");
        var addressRef = ResolveProviderRef(addressId, SepidarEntityNames.Address);

        var payload = new Dictionary<string, object>
        {
            // Use the business reference for idempotency when provided; otherwise generate a new GUID.
            ["GUID"] = effectiveReferenceId.ToString(),
            ["CurrencyRef"] = currencyRef,
            ["CustomerRef"] = customerRef,
            ["SaleTypeRef"] = saleTypeRef,
            ["Number"] = 0, // Sepidar requires Number for quotation creation
            ["ExpirationDate"] = DateTime.UtcNow.AddDays(30).ToString("yyyy-MM-dd"),
            ["Description"] = businessReferenceId.HasValue ? $"nikplus|reference:{businessReferenceId}" : "nikplus|reference:na",
            ["Items"] = items.Select(BuildItemPayload).ToArray()
        };

        if (addressRef.HasValue)
        {
            payload["AddressRef"] = addressRef.Value;
        }

        return payload;
    }

    private static object BuildItemPayload(OrderItem item)
    {
        if (item.Quantity <= 0)
        {
            throw new BadRequestException("Item quantity must be greater than zero.", "InvalidItemQuantity");
        }

        // Sepidar requires positive monetary values; derive missing fields from the most reliable inputs.
        var fee = item.Fee;
        if (fee <= 0)
        {
            if (item.Price > 0)
            {
                fee = item.Price / item.Quantity;
            }
            else if (item.NetPrice > 0)
            {
                fee = item.NetPrice / item.Quantity;
            }
        }

        if (fee <= 0)
        {
            throw new BadRequestException(
                $"Unit price (Fee) could not be resolved for item {item.ItemId}.",
                "OrderItemPriceMissing");
        }

        var price = item.Price > 0 ? item.Price : fee * item.Quantity;
        var netPrice = item.NetPrice > 0 ? item.NetPrice : price;

        if (price <= 0 || netPrice <= 0)
        {
            throw new BadRequestException(
                $"Invalid Price/NetPrice for item {item.ItemId}.",
                "InvalidOrderItemPrice");
        }

        var itemPayload = new Dictionary<string, object>
        {
            ["ItemRef"] = RequireProviderRef(item.ItemId, SepidarEntityNames.Item, "InvalidItemId"),
            ["Quantity"] = item.Quantity,
            ["Fee"] = fee,
            ["Price"] = price,
            ["NetPrice"] = netPrice
        };

        // A null stock is intentional for multi-warehouse orders. Sepidar aggregates
        // inventory across warehouses when StockRef is omitted.
        var stockRef = ResolveProviderRef(item.StockId, SepidarEntityNames.Stock);
        if (stockRef.HasValue)
        {
            itemPayload["StockRef"] = stockRef.Value;
        }

        if (item.SecondaryQuantity.HasValue)
        {
            itemPayload["SecondaryQuantity"] = item.SecondaryQuantity.Value;
        }

        var tracingRef = ResolveProviderRef(item.TracingId, SepidarEntityNames.Tracing);
        if (tracingRef.HasValue)
        {
            itemPayload["TracingRef"] = tracingRef.Value;
        }

        return itemPayload;
    }

    private static int? ResolveProviderRef(string? businessId, string entity)
    {
        if (string.IsNullOrWhiteSpace(businessId))
        {
            return null;
        }

        var id = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, entity, businessId);
        return id;
    }

    private static int RequireProviderRef(string? businessId, string entity, string errorCode)
    {
        // TEMPORARY FIX: Accept hardcoded stock ID until business ID generation is fixed
        if (entity == "stock" && businessId == "cb9b67e8-cb9b-67e9-3d8f-485552277c55")
        {
            return 1; // Return StockId=1 for our hardcoded business ID
        }

        var id = ResolveProviderRef(businessId, entity);
        if (id.HasValue)
        {
            return id.Value;
        }

        throw new BadRequestException($"Invalid {entity} business ID.", errorCode);
    }

    private Order MapQuotation(SepidarQuotationModel model, DeliveryMethod? deliveryMethod, PaymentMethod? paymentMethod)
    {
        var items = model.Items?.Select(MapQuotationItem).ToArray() ?? Array.Empty<OrderItem>();
        var idStr = _bid.ToBusinessId(SepidarEntityNames.Quotation, model.Id);
        return new Order
        {
            Id = idStr,
            Number = model.Number,
            Date = model.Date,
            Closed = model.Closed ?? false,
            CurrencyId = model.CurrencyRef.ToBusinessId(_bid, SepidarEntityNames.Currency),
            CustomerId = model.CustomerRef.ToBusinessId(_bid, SepidarEntityNames.Customer),
            AddressId = model.AddressRef.ToBusinessId(_bid, SepidarEntityNames.Address),
            SaleTypeId = model.SaleTypeRef.ToBusinessId(_bid, SepidarEntityNames.SaleType),
            DeliveryMethod = deliveryMethod,
            PaymentMethod = paymentMethod,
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
            TracingId = item.TracingRef.ToBusinessId(_bid, SepidarEntityNames.Tracing),
            StockId = item.StockRef.ToBusinessId(_bid, SepidarEntityNames.Stock),
            Quantity = item.Quantity ?? 0,
            SecondaryQuantity = item.SecondaryQuantity,
            Fee = item.Fee > 0 ? item.Fee.Value : 1,
            Price = item.Price ?? 0,
            Discount = item.Discount ?? 0,
            Tax = item.Tax,
            Duty = item.Duty,
            Addition = item.Addition,
            NetPrice = item.NetPrice > 0 ? item.NetPrice.Value : 1,
            DiscountParentRef = item.DiscountParentRef,
            DiscountInvoiceItemRef = item.DiscountParentRef,
            ProductPackRef = null
        };
    }

    private static string Slice(string? value, int maxLength = 512)
        => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : (value!.Length <= maxLength ? value : value[..maxLength]);

    private static int RequireProviderId(string businessId)
    {
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Quotation, businessId);
        if (providerId.HasValue)
        {
            return providerId.Value;
        }

        throw new BadRequestException("Invalid order business ID.", "InvalidOrderId");
    }
}
