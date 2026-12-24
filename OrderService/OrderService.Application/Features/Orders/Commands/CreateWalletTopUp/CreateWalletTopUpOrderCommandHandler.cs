using ErrorHandling.Core.Exceptions;
using EventBus.Abstractions;
using CacheExtension.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Application.Features.Orders.Events;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;

namespace OrderService.Application.Features.Orders.Commands.CreateWalletTopUp;

public sealed class CreateWalletTopUpOrderCommandHandler : IRequestHandler<CreateWalletTopUpOrderCommand, OrderDto>
{
    private const decimal MinAmount = 1000;
    private const decimal MaxAmount = 500_000_000_000;

    private readonly IOrderRepository _repository;
    private readonly ICustomerResolver _customerResolver;
    private readonly ICatalogResolver _catalogResolver;
    private readonly IEventBus _eventBus;
    private readonly ICacheService _cache;
    private readonly WalletTopUpIdempotencyOptions _idempotencyOptions;
    private readonly ILogger<CreateWalletTopUpOrderCommandHandler> _logger;

    public CreateWalletTopUpOrderCommandHandler(
        IOrderRepository repository,
        ICustomerResolver customerResolver,
        ICatalogResolver catalogResolver,
        IEventBus eventBus,
        ICacheService cache,
        IOptions<WalletTopUpIdempotencyOptions> idempotencyOptions,
        ILogger<CreateWalletTopUpOrderCommandHandler> logger)
    {
        _repository = repository;
        _customerResolver = customerResolver;
        _catalogResolver = catalogResolver;
        _eventBus = eventBus;
        _cache = cache;
        _idempotencyOptions = idempotencyOptions.Value;
        _logger = logger;
    }

    public async Task<OrderDto> Handle(CreateWalletTopUpOrderCommand request, CancellationToken cancellationToken)
    {
        if (request.TopUpIntentId == Guid.Empty)
        {
            throw new BadRequestException("TopUpIntentId is required.", "InvalidTopUpIntentId");
        }

        if (request.Amount < MinAmount)
        {
            throw new BadRequestException($"Amount must be at least {MinAmount} Rials.", "AmountTooSmall");
        }

        if (request.Amount > MaxAmount)
        {
            throw new BadRequestException($"Amount cannot exceed {MaxAmount} Rials.", "AmountTooLarge");
        }

        var amount = decimal.Round(request.Amount, 0, MidpointRounding.AwayFromZero);
        var cacheKey = BuildCacheKey(request.TopUpIntentId);
        var pendingEntry = new WalletTopUpIntentCacheEntry(
            request.TopUpIntentId,
            request.UserId,
            amount,
            WalletTopUpIntentCacheEntry.PendingStatus,
            DateTimeOffset.UtcNow,
            Order: null);

        var claimed = await _cache.TrySetAsync(cacheKey, pendingEntry, _idempotencyOptions.Ttl, cancellationToken)
            .ConfigureAwait(false);
        if (!claimed)
        {
            return await WaitForCachedOrderAsync(cacheKey, request, amount, cancellationToken).ConfigureAwait(false);
        }

        var orderCreated = false;
        try
        {
            if (string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                throw new BadRequestException("PhoneNumber is required for wallet top-up order creation.", "PhoneNumberRequired");
            }

            var customerId = await _customerResolver.GetCustomerIdByPhoneAsync(request.PhoneNumber, cancellationToken)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new BadRequestException("CustomerId could not be resolved for wallet top-up.", "InvalidCustomerId");
            }

            var catalogDefaults = await _catalogResolver.GetDefaultsAsync(cancellationToken).ConfigureAwait(false);
            if (!catalogDefaults.HasWalletTopUpDefaults)
            {
                throw new BadRequestException(
                    "Catalog defaults for wallet top-up could not be resolved.",
                    "WalletTopUpCatalogDefaultsMissing");
            }

            var orderItem = new OrderItem
            {
                Id = Guid.NewGuid().ToString(),
                ItemId = catalogDefaults.WalletTopUpItemId!,
                StockId = catalogDefaults.StockId,
                SaleTypeId = catalogDefaults.SaleTypeId,
                Quantity = 1,
                Fee = (double)amount,
                Price = (double)amount,
                Discount = 0,
                Tax = 0,
                Duty = 0,
                Addition = 0,
                NetPrice = (double)amount
            };

            var order = await _repository.CreateAsync(
                    businessReferenceId: request.TopUpIntentId,
                    customerId: customerId,
                    currencyId: catalogDefaults.CurrencyId,
                    saleTypeId: catalogDefaults.SaleTypeId,
                    stockId: catalogDefaults.StockId,
                    addressId: null,
                    deliveryMethod: null,
                    paymentMethod: PaymentMethod.OnlinePayment,
                    totalAmount: (double)amount,
                    items: [orderItem],
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            orderCreated = true;

            var mapped = Map(order);
            var completedEntry = pendingEntry with
            {
                Status = WalletTopUpIntentCacheEntry.CompletedStatus,
                Order = mapped
            };
            await _cache.SetAsync(cacheKey, completedEntry, _idempotencyOptions.Ttl, cancellationToken).ConfigureAwait(false);

            await PublishOrderCreatedAsync(mapped, cancellationToken).ConfigureAwait(false);
            return mapped;
        }
        catch
        {
            if (!orderCreated)
            {
                await _cache.RemoveAsync(cacheKey, CancellationToken.None).ConfigureAwait(false);
            }

            throw;
        }
    }

    private async Task<OrderDto> WaitForCachedOrderAsync(
        string cacheKey,
        CreateWalletTopUpOrderCommand request,
        decimal amount,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + _idempotencyOptions.PendingWait;
        WalletTopUpIntentCacheEntry? lastEntry = null;

        while (DateTimeOffset.UtcNow <= deadline)
        {
            var entry = await _cache.GetAsync<WalletTopUpIntentCacheEntry>(cacheKey, cancellationToken).ConfigureAwait(false);
            if (entry is null)
            {
                throw new ConflictException("Wallet top-up idempotency claim expired before completion.", "WalletTopUpIdempotencyExpired");
            }

            ValidateCachedIntent(entry, request, amount);
            lastEntry = entry;

            if (entry.IsCompleted)
            {
                _logger.LogInformation(
                    "Idempotent wallet top-up order create hit for IntentId={TopUpIntentId}. Returning existing OrderId={OrderId}.",
                    request.TopUpIntentId,
                    entry.Order!.Id);
                return entry.Order;
            }

            await Task.Delay(_idempotencyOptions.PendingPoll, cancellationToken).ConfigureAwait(false);
        }

        _logger.LogWarning(
            "Wallet top-up intent {TopUpIntentId} is already claimed but no completed order was available after {WaitMs} ms. LastStatus={Status}.",
            request.TopUpIntentId,
            _idempotencyOptions.PendingWait.TotalMilliseconds,
            lastEntry?.Status ?? "missing");
        throw new ConflictException("Wallet top-up order creation is already in progress.", "WalletTopUpIdempotencyPending");
    }

    private static void ValidateCachedIntent(
        WalletTopUpIntentCacheEntry entry,
        CreateWalletTopUpOrderCommand request,
        decimal amount)
    {
        if (entry.TopUpIntentId != request.TopUpIntentId ||
            !string.Equals(entry.UserId, request.UserId, StringComparison.Ordinal) ||
            entry.Amount != amount)
        {
            throw new ConflictException("TopUpIntentId was already used with different wallet top-up data.", "WalletTopUpIntentConflict");
        }
    }

    private static string BuildCacheKey(Guid topUpIntentId)
        => $"order:wallet-topup:intent:{topUpIntentId:N}";

    private async Task PublishOrderCreatedAsync(OrderDto order, CancellationToken cancellationToken)
    {
        try
        {
            await _eventBus.PublishAsync(new OrderCreated
            {
                OrderId = order.Id,
                AddressId = order.AddressId,
                CurrencyId = order.CurrencyId ?? string.Empty,
                CorrelationId = order.CustomerId ?? string.Empty,
                CustomerId = order.CustomerId ?? string.Empty,
                ItemCount = order.Items.Count,
                OrderDate = DateTime.Now,
                OrderNumber = order.Number,
                TotalAmount = (decimal)(order.NetPrice ?? 0)
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish OrderCreated event for wallet top-up OrderId={OrderId}.", order.Id);
        }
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
