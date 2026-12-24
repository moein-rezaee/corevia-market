using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ErrorHandling.Core.Exceptions;
using CacheExtension.Abstractions;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using EventBus.Abstractions;
using OrderService.Application.Features.Orders.Events;
using System.Collections.Concurrent;
using System.Net;

namespace OrderService.Application.Features.Orders.Commands.Create;

public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderDto>
{
    private readonly IOrderRepository _provider;
    private readonly ICustomerResolver _customerResolver;
    private readonly ICatalogResolver _catalogResolver;
    private readonly ILogger<CreateOrderCommandHandler> _logger;
    private readonly IEventBus _eventBus;
    private readonly ICacheService _cache;
    private readonly OrderIdempotencyOptions _idempotencyOptions;
    private static readonly ConcurrentDictionary<Guid, (OrderDto Order, DateTimeOffset CreatedAt)> _orderByBasket = new();
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> _basketLocks = new();
    private static readonly TimeSpan DedupTtl = TimeSpan.FromHours(24);


    public CreateOrderCommandHandler(
        IOrderRepository provider,
        ICustomerResolver customerResolver,
        ICatalogResolver catalogResolver,
        ILogger<CreateOrderCommandHandler> logger,
        IEventBus eventBus,
        ICacheService cache,
        IOptions<OrderIdempotencyOptions> idempotencyOptions)
    {
        _provider = provider;
        _customerResolver = customerResolver;
        _catalogResolver = catalogResolver;
        _logger = logger;
        _eventBus = eventBus;
        _cache = cache;
        _idempotencyOptions = idempotencyOptions.Value;
    }

    public async Task<OrderDto> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        if (_idempotencyOptions.Enabled && request.BasketId.HasValue)
        {
            return await HandlePersistedIdempotencyAsync(request, cancellationToken).ConfigureAwait(false);
        }

        CleanupExpiredDedupEntries();
        if (request.BasketId.HasValue && _orderByBasket.TryGetValue(request.BasketId.Value, out var cached))
        {
            _logger.LogWarning(
                "Idempotent order create hit for BasketId={BasketId}. Returning existing OrderId={OrderId}.",
                request.BasketId,
                cached.Order.Id);
            return cached.Order;
        }

        SemaphoreSlim? basketLock = null;
        if (request.BasketId.HasValue)
        {
            basketLock = _basketLocks.GetOrAdd(request.BasketId.Value, _ => new SemaphoreSlim(1, 1));
            await basketLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        try
        {
            if (request.BasketId.HasValue && _orderByBasket.TryGetValue(request.BasketId.Value, out cached))
            {
                _logger.LogWarning(
                    "Idempotent order create hit (inside lock) for BasketId={BasketId}. Returning existing OrderId={OrderId}.",
                    request.BasketId,
                    cached.Order.Id);
                return cached.Order;
            }

            var mapped = await CreateOrderCoreAsync(request, cancellationToken).ConfigureAwait(false);
            if (request.BasketId.HasValue)
            {
                _orderByBasket[request.BasketId.Value] = (mapped, DateTimeOffset.UtcNow);
            }
            return mapped;
        }
        finally
        {
            basketLock?.Release();
        }
    }

    /// <summary>
    /// Persisted, cross-instance, restart-surviving version of the same
    /// dedup guarantee, backed by Redis (docs/specs/sepidardb-provider-development-roadmap.md,
    /// Item C). "Claim" uses Redis's atomic SET-if-not-exists
    /// (ICacheService.TrySetAsync) so two concurrent requests for the same
    /// BasketId can never both proceed - exactly one wins the claim, the
    /// other waits briefly for that winner's result. Worst case on any
    /// failure (Redis restart, crash mid-claim) is identical to today's
    /// in-memory-only behavior - never worse.
    /// </summary>
    private async Task<OrderDto> HandlePersistedIdempotencyAsync(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var basketId = request.BasketId!.Value;
        var resultKey = IdempotencyResultKey(basketId);
        var claimKey = IdempotencyClaimKey(basketId);

        var existing = await _cache.GetAsync<OrderDto>(resultKey, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            _logger.LogWarning(
                "Persisted idempotent order create hit for BasketId={BasketId}. Returning existing OrderId={OrderId}.",
                basketId,
                existing.Id);
            return existing;
        }

        var claimed = await _cache
            .TrySetAsync(claimKey, true, TimeSpan.FromSeconds(Math.Max(1, _idempotencyOptions.ClaimTtlSeconds)), cancellationToken)
            .ConfigureAwait(false);

        if (!claimed)
        {
            var winnerResult = await WaitForResultAsync(resultKey, cancellationToken).ConfigureAwait(false);
            if (winnerResult is not null)
            {
                return winnerResult;
            }

            throw new ConflictException(
                "An order for this basket is already being created. Retry shortly.",
                "OrderCreationInProgress");
        }

        try
        {
            var mapped = await CreateOrderCoreAsync(request, cancellationToken).ConfigureAwait(false);
            await _cache
                .SetAsync(resultKey, mapped, TimeSpan.FromHours(Math.Max(1, _idempotencyOptions.ResultTtlHours)), cancellationToken)
                .ConfigureAwait(false);
            return mapped;
        }
        catch
        {
            // Release the claim on failure so a retry for the same BasketId
            // is not stuck waiting out the full ClaimTtl.
            await _cache.RemoveAsync(claimKey, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    private async Task<OrderDto?> WaitForResultAsync(string resultKey, CancellationToken cancellationToken)
    {
        var attempts = Math.Max(1, _idempotencyOptions.WaitForResultAttempts);
        var delay = TimeSpan.FromMilliseconds(Math.Max(0, _idempotencyOptions.WaitForResultDelayMilliseconds));

        for (var i = 0; i < attempts; i++)
        {
            var result = await _cache.GetAsync<OrderDto>(resultKey, cancellationToken).ConfigureAwait(false);
            if (result is not null)
            {
                return result;
            }

            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    private static string IdempotencyClaimKey(Guid basketId) => $"orderservice:order-idempotency:claim:{basketId}";
    private static string IdempotencyResultKey(Guid basketId) => $"orderservice:order-idempotency:result:{basketId}";

    private async Task<OrderDto> CreateOrderCoreAsync(CreateOrderCommand request, CancellationToken cancellationToken)
    {
            _logger.LogInformation("Creating order for user {UserId}, customer {CustomerId}, items: {ItemCount}", request.UserId, request.CustomerId, request.Items.Count);


            if (request.Items.Count == 0)
            {
                throw new BadRequestException("Order must have at least one item.", "EmptyOrder");
            }

            // Explicit upstream product codes are verified before customer
            // resolution, which may create a customer. This keeps a bad SKU
            // from leaving a partial side effect or reaching SepidarDB.
            var requestedItems = request.Items.ToArray();
            var resolvedProductIds = new string?[requestedItems.Length];
            for (var index = 0; index < requestedItems.Length; index++)
            {
                var productCode = requestedItems[index].ProductCode;
                if (productCode is not null)
                {
                    resolvedProductIds[index] = await ResolveRequiredProductCodeAsync(productCode, cancellationToken)
                        .ConfigureAwait(false);
                }
            }

            // Resolve or create customer if CustomerId is not provided
            var customerId = request.CustomerId;
            var customerPhone = string.IsNullOrWhiteSpace(request.CustomerPhone)
                ? request.PhoneNumber
                : request.CustomerPhone;
            var customerEmail = request.CustomerEmail;

            if (string.IsNullOrWhiteSpace(customerId))
            {
                if (string.IsNullOrWhiteSpace(customerPhone) && string.IsNullOrWhiteSpace(customerEmail))
                {
                    throw new BadRequestException(
                        "Customer phone or email is required when CustomerId is missing.",
                        "InvalidCustomerIdentity");
                }

                var firstName = string.IsNullOrWhiteSpace(request.CustomerFirstName)
                    ? "Guest"
                    : request.CustomerFirstName;
                var lastName = request.CustomerLastName ?? string.Empty;

                var resolved = await _customerResolver
                    .GetOrCreateCustomerAsync(
                        firstName,
                        lastName,
                        customerPhone ?? string.Empty,
                        customerEmail,
                        request.BillingAddress,
                        request.BillingCity,
                        request.BillingState,
                        request.BillingPostcode,
                        nationalId: request.CustomerNationalId,
                        customerCode: request.CustomerCode,
                        lookupFields: request.CustomerLookupFields,
                        cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

                customerId = resolved.CustomerId;
                if (resolved.WasCreated && !string.IsNullOrWhiteSpace(customerId))
                {
                    _logger.LogInformation("Created customer {CustomerId} for order create flow.", customerId);
                }
            }

            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new BadRequestException("CustomerId could not be resolved for order creation.", "InvalidCustomerId");
            }

            var orderItems = new List<OrderItem>(requestedItems.Length);
            for (var index = 0; index < requestedItems.Length; index++)
            {
                var i = requestedItems[index];
                var itemId = resolvedProductIds[index];
                if (itemId is null)
                {
                    itemId = await ResolveOrderItemIdAsync(i.ItemId, cancellationToken).ConfigureAwait(false);
                }
                orderItems.Add(new OrderItem
                {
                    Id = Guid.NewGuid().ToString(),
                    ItemId = itemId,
                    TracingId = i.TracingId,
                    StockId = string.IsNullOrWhiteSpace(i.StockId) ? request.StockId : i.StockId,
                    SaleTypeId = i.SaleTypeId,
                    UnitId = i.UnitId,
                    Quantity = i.Quantity,
                    SecondaryQuantity = i.SecondaryQuantity,
                    Fee = i.Fee,
                    Price = i.Price,
                    Discount = i.Discount,
                    Tax = i.Tax,
                    Duty = i.Duty,
                    Addition = i.Addition,
                    NetPrice = i.NetPrice
                });
            }

            var order = await _provider.CreateAsync(
                businessReferenceId: request.BasketId,
                customerId: customerId,
                currencyId: request.CurrencyId,
                stockId: request.StockId,
                saleTypeId: request.SaleTypeId,
                addressId: request.AddressId,
                deliveryMethod: request.DeliveryMethod,
                paymentMethod: request.PaymentMethod,
                totalAmount: (double)request.TotalAmount,
                items: orderItems,
                cancellationToken: cancellationToken,
                description: request.Description).ConfigureAwait(false);

            var totalAmount = 0d;
            foreach (var item in order.Items)
            {
                totalAmount += item.NetPrice;
            }

            try
            {
                await _eventBus.PublishAsync(new OrderCreated
                {
                    OrderId = order.Id,
                    AddressId = order.AddressId,
                    CurrencyId = order.CurrencyId,
                    CorrelationId = order.CustomerId,
                    CustomerId = order.CustomerId,
                    ItemCount = order.Items.Count,
                    OrderDate = DateTime.Now,
                    OrderNumber = order.Number,
                    TotalAmount = (decimal)totalAmount
                }, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish OrderCreated event for OrderId={OrderId}. Order creation will continue.", order.Id);
            }

            return Map(order);
    }

    private static void CleanupExpiredDedupEntries()
    {
        var threshold = DateTimeOffset.UtcNow - DedupTtl;
        foreach (var pair in _orderByBasket)
        {
            if (pair.Value.CreatedAt < threshold)
            {
                _orderByBasket.TryRemove(pair.Key, out _);
            }
        }
    }

    private async Task<string> ResolveOrderItemIdAsync(string itemId, CancellationToken cancellationToken)
    {
        var resolved = await _catalogResolver.ResolveProductByCodeAsync(itemId, cancellationToken).ConfigureAwait(false);
        if (resolved is { Exists: true, Active: true } && !string.IsNullOrWhiteSpace(resolved.ProductId))
        {
            return resolved.ProductId;
        }

        return itemId;
    }

    private async Task<string> ResolveRequiredProductCodeAsync(string productCode, CancellationToken cancellationToken)
    {
        var normalizedCode = productCode.Trim();
        if (normalizedCode.Length == 0)
        {
            throw new BadRequestException("ProductCode must not be empty.", "InvalidProductCode");
        }

        var resolved = await _catalogResolver
            .ResolveProductByCodeAsync(normalizedCode, cancellationToken)
            .ConfigureAwait(false);

        if (resolved is null)
        {
            throw new ExternalServiceException(
                "Catalog product verification is unavailable; the order was not created.",
                HttpStatusCode.BadGateway,
                "CatalogProductVerificationUnavailable");
        }

        if (!resolved.Exists)
        {
            throw new BadRequestException(
                "The supplied ProductCode does not match a Catalog product.",
                "ProductCodeNotFound");
        }

        if (!resolved.Active)
        {
            throw new BadRequestException(
                "The supplied ProductCode refers to an inactive Catalog product.",
                "ProductCodeInactive");
        }

        if (string.IsNullOrWhiteSpace(resolved.ProductId))
        {
            throw new ExternalServiceException(
                "Catalog returned an incomplete product mapping; the order was not created.",
                HttpStatusCode.BadGateway,
                "CatalogProductResolutionInvalid");
        }

        return resolved.ProductId.Trim();
    }

    private static OrderDto Map(Order order)
        => new(
            order.Id,
            order.Number,
            order.Date,
            order.Closed,
            order.CurrencyId,
            order.CustomerId,
            order.AddressId,
            order.SaleTypeId,
            order.DeliveryMethod,
            order.PaymentMethod,
            order.DiscountOnCustomer,
            order.Price,
            order.Discount,
            order.Tax,
            order.Duty,
            order.Addition,
            order.NetPrice,
            order.Description,
            order.ExpirationDate,
            order.Items.Select(i => new OrderItemDto(
                i.Id,
                i.ItemId,
                i.ItemTitle,
                i.TracingId,
                i.StockId,
                i.SaleTypeId,
                i.UnitId,
                i.Quantity,
                i.SecondaryQuantity,
                i.Fee,
                i.Price,
                i.Discount,
                i.Tax,
                i.Duty,
                i.Addition,
                i.NetPrice)).ToArray(),
            order.ProviderOrderId,
            order.SepidarSyncStatus,
            order.SepidarSyncError);
}
