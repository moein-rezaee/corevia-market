using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Helpers;
using BasketService.Application.Options.Common;
using BasketService.Domain.Entities;
using BasketService.Domain.Enums;
using BasketService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BasketService.Application.Features.Baskets.Commands.Checkout;

public sealed class CheckoutBasketCommandHandler : IRequestHandler<CheckoutBasketCommand, BasketCheckoutResultDto>
{
    private readonly IBasketRepository _repository;
    private readonly ICatalogService _catalogService;
    private readonly ICustomerService _customerService;
    private readonly IOrderService _orderService;
    private readonly IPaymentService _paymentService;
    private readonly ILogger<CheckoutBasketCommandHandler> _logger;
    private readonly BasketLimitsOptions _limits;

    public CheckoutBasketCommandHandler(
        IBasketRepository repository,
        ICatalogService catalogService,
        ICustomerService customerService,
        IOrderService orderService,
        IPaymentService paymentService,
        ILogger<CheckoutBasketCommandHandler> logger,
        IOptions<BasketLimitsOptions> limitsOptions)
    {
        _repository = repository;
        _catalogService = catalogService;
        _customerService = customerService;
        _orderService = orderService;
        _paymentService = paymentService;
        _logger = logger;
        _limits = limitsOptions.Value;
    }

    public async Task<BasketCheckoutResultDto> Handle(CheckoutBasketCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(typeof(DeliveryMethodType), request.DeliveryMethod))
            throw new BadRequestException("Invalid delivery method.", "InvalidDeliveryMethod");

        if (!Enum.IsDefined(typeof(Domain.Entities.PaymentMethod), request.PaymentMethod))
            throw new BadRequestException("Invalid payment method.", "InvalidPaymentMethod");

        // Business rule: CodPost (2) cannot be combined with PayInStore (2)
        if (request.DeliveryMethod == (int)DeliveryMethodType.CodPost && request.PaymentMethod == (int)Domain.Entities.PaymentMethod.PayInStore)
            throw new BadRequestException("Cannot use PayInStore payment method with CodPost delivery.", "InvalidPaymentDeliveryCombination");

        var basket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false);
        if (basket is null)
            throw new NotFoundException("Basket not found for current user.", "BasketNotFound");
        await BasketCheckoutLockRecovery.EnsureNotLockedAsync(
            _repository,
            basket,
            "CheckoutInProgress",
            "Checkout is already in progress from another device. Please wait and refresh your cart.",
            cancellationToken).ConfigureAwait(false);
        if (basket.Status == BasketStatus.CheckedOut)
            throw new ConflictException("This cart was already checked out from another device. Your cart will be refreshed.", "BasketAlreadyCheckedOut");
        if (basket.Status != BasketStatus.Active)
            throw new ConflictException("Basket state changed on another device. Your cart will be refreshed.", "BasketStateConflict");
        if (basket.Items.Count == 0)
            throw new BadRequestException("Basket is empty.", "EmptyBasket");

        string? resolvedCustomerId = null;

        // Self-heal address selection: if cart address is missing/stale, sync once from customer profile by phone.
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            resolvedCustomerId = await _customerService.GetCustomerIdByPhoneAsync(request.PhoneNumber, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(resolvedCustomerId))
            {
                throw new BadRequestException(
                    "اطلاعات مشتری در سیستم مالی یافت نشد یا به‌روز نیست. لطفاً با پشتیبانی تماس بگیرید.",
                    "CustomerProfileNotFound");
            }

            var customerAddressIds = await _customerService.GetAddressIdsByPhoneAsync(request.PhoneNumber, cancellationToken).ConfigureAwait(false);
            if (customerAddressIds.Count > 0)
            {
                var hasValidBasketAddress = basket.AddressId.HasValue && basket.AddressId.Value != Guid.Empty;
                var basketAddressIsKnown = hasValidBasketAddress && customerAddressIds.Contains(basket.AddressId!.Value);
                if (!basketAddressIsKnown)
                {
                    basket.AddressId = customerAddressIds.First();
                    basket.UpdatedAt = DateTimeOffset.UtcNow;
                    await PersistBasketUpdateOrThrowConflictAsync(
                        basket,
                        "BasketPersistenceConflict",
                        "Basket state could not be synchronized. Please refresh and try again.",
                        cancellationToken).ConfigureAwait(false);
                }
            }
        }

        if (basket.AddressId is null || basket.AddressId == Guid.Empty)
            throw new BadRequestException("Address is required for checkout.", "AddressRequired");

        var duplicateGroups = BasketCleanup.FindDuplicateGroups(basket);
        if (duplicateGroups.Count > 0)
        {
            var duplicateSummary = string.Join(", ", duplicateGroups.Select(g => g.ItemId.ToString()));
            _logger.LogWarning(
                "Checkout blocked for basket {BasketId}: duplicate logical items detected. ItemIds: {ItemIds}",
                basket.Id,
                duplicateSummary);

            throw new BadRequestException(
                "کالای تکراری در سبد خرید شما وجود دارد. لطفاً کالاهای تکراری را حذف کنید و دوباره تلاش کنید.",
                "DuplicateBasketItems");
        }

        // Step 0: Guest basket merge (if IsGuest)
        if (basket.IsGuest)
        {
            // Merge guest basket with user's basket (stub)
            // In real implementation, fetch user's basket, merge items, and update DB
            // For now, throw error to prevent guest checkout
            throw new BadRequestException("Guest baskets cannot be checked out. Please log in.", "GuestBasketCheckoutNotAllowed");
        }

        // Step 0.5: Coupon code validation (INACTIVE - will be enabled with CouponService)
        if (!string.IsNullOrWhiteSpace(basket.CouponCode))
        {
            // Coupon functionality is currently inactive
            throw new BadRequestException("Coupon functionality is not yet available. Please remove the coupon code and try again.", "CouponFeatureInactive");
        }

        // Step 0.6: Max quantity enforcement
        var overLimitItems = basket.Items.Where(i => i.MaxQuantity.HasValue && i.Quantity > i.MaxQuantity.Value).ToList();
        if (overLimitItems.Count > 0)
        {
            var adjustmentMessages = BuildMaxQuantityAdjustmentMessages(overLimitItems);
            await ApplyMaxQuantityAdjustmentsAsync(basket, overLimitItems, cancellationToken).ConfigureAwait(false);

            var detail = adjustmentMessages.Length > 0
                ? string.Join("; ", adjustmentMessages)
                : "Quantity exceeds allowed maximum for one or more items.";

            throw new BadRequestException(
                BuildHumanValidationMessage(adjustmentMessages, detail),
                "CheckoutValidationFailed",
                adjustmentMessages.Length > 0
                    ? new Dictionary<string, string[]> { ["adjustments"] = adjustmentMessages }
                    : null);
        }

        // Step 0.7: Basket limits (item count, total price, weight, etc.)
        int maxItems = _limits.MaxItems;
        decimal maxTotalPrice = _limits.MaxTotalPrice;
        if (basket.Items.Count > maxItems)
            throw new BadRequestException($"حداکثر تعداد محصولات قابل ثبت در هر فاکتور {maxItems} مورد است.", "BasketItemLimitExceeded");
        if (basket.Items.Sum(i => i.NetPrice ?? 0) > maxTotalPrice)
        {
            var maxTotalPriceToman = decimal.Truncate(maxTotalPrice / 10m);
            throw new BadRequestException($"سقف مبلغ مجاز هر فاکتور {maxTotalPriceToman:N0} تومان است.", "BasketTotalPriceLimitExceeded");
        }

        // Step 0.8: Validate and sync basket items with latest catalog info (qty + price)
        // Filter out invalid items (empty ItemId or zero quantity)
        var validItems = basket.Items.Where(i => i.ItemId != Guid.Empty && i.Quantity > 0).ToList();
        if (validItems.Count == 0)
            throw new BadRequestException("Basket contains no valid items.", "NoValidItems");

        var missingSaleTypes = validItems.Where(i => !i.SaleTypeId.HasValue).ToList();
        if (missingSaleTypes.Count > 0)
            throw new BadRequestException("SaleTypeId is required for all items.", "SaleTypeRequired");

        var saleTypeIds = validItems.Select(i => i.SaleTypeId!.Value).Distinct().ToArray();
        if (saleTypeIds.Length > 1)
            throw new BadRequestException("All items must share the same sale type.", "MixedSaleTypes");

        var saleTypeId = saleTypeIds[0].ToString();

        var checkoutItems = validItems.Select(i => new CheckoutItemRequest(
            i.ItemId, (int)i.Quantity, i.SaleTypeId!.Value.ToString(), i.UnitId?.ToString())).ToArray();
        var validationResult = await _catalogService.ValidateCheckoutAsync(checkoutItems, cancellationToken).ConfigureAwait(false);
        var catalogValidationUnavailable = IsCatalogValidationUnavailable(validItems, validationResult);

        if (catalogValidationUnavailable)
        {
            _logger.LogWarning(
                "CatalogService checkout validation is temporarily unavailable for basket {BasketId}. Checkout is blocked before order/payment creation to prevent a stale-stock sale.",
                basket.Id);

            // A cached basket is only a browsing snapshot. It must never be used as
            // the authority for committing an order, because inventory can change
            // between adding an item and going to the payment gateway.
            throw new ExternalServiceException(
                "موجودی و قیمت کالاها در حال حاضر قابل تأیید نیست. هیچ سفارش یا پرداختی ثبت نشد؛ لطفاً چند لحظه دیگر دوباره تلاش کنید.",
                System.Net.HttpStatusCode.ServiceUnavailable,
                "CatalogValidationUnavailable");
        }

        if (!catalogValidationUnavailable && !validationResult.IsValid)
        {
            var adjustmentMessages = BuildValidationAdjustmentMessages(validItems, validationResult);
            await ApplyValidationAdjustmentsAsync(basket, validItems, validationResult, cancellationToken).ConfigureAwait(false);

            var detail = adjustmentMessages.Length > 0
                ? string.Join("; ", adjustmentMessages)
                : string.Join("; ", validationResult.Errors);

            throw new BadRequestException(
                $"Checkout validation failed: {detail}",
                "CheckoutValidationFailed",
                adjustmentMessages.Length > 0
                    ? new Dictionary<string, string[]> { ["adjustments"] = adjustmentMessages }
                    : null);
        }

        // Sync prices and tax from validation result (only for valid items)
        foreach (var item in validItems)
        {
            var validatedItem = validationResult.Items.FirstOrDefault(v => v.ItemId == item.ItemId);
            if (validatedItem is not null)
            {
                item.UnitPrice = validatedItem.UnitPrice;
                item.TaxAmount = validatedItem.TaxAmount;
                item.NetPrice = validatedItem.UnitPrice * item.Quantity;
            }
        }

        var currencyIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in validItems)
        {
            var validatedItem = validationResult.Items.FirstOrDefault(v => v.ItemId == item.ItemId);
            if (validatedItem is null || validatedItem.UnitPrice <= 0 || string.IsNullOrWhiteSpace(validatedItem.CurrencyId))
            {
                throw new BadRequestException($"Price/CurrencyId could not be resolved for item {item.ItemId}.", "PriceNotResolved");
            }

            item.UnitPrice = validatedItem.UnitPrice;
            item.NetPrice = item.UnitPrice.Value * item.Quantity;
            currencyIds.Add(validatedItem.CurrencyId);
        }

        var zeroPriceItems = validItems
            .Where(i => !i.UnitPrice.HasValue || i.UnitPrice.Value <= 0 || !i.NetPrice.HasValue || i.NetPrice.Value <= 0)
            .Select(i => i.ItemId)
            .ToArray();
        if (zeroPriceItems.Length > 0)
        {
            throw new BadRequestException(
                $"Some items have no valid price and cannot be checked out: {string.Join(", ", zeroPriceItems)}",
                "ProductPriceNotAvailable");
        }

        if (currencyIds.Count != 1)
            throw new BadRequestException("All items must share the same currency.", "MixedCurrencies");

        var currencyId = currencyIds.First();

        Dictionary<Guid, string> stockLookup = new(EqualityComparer<Guid>.Default);
        if (!catalogValidationUnavailable)
        {
            var duplicateStockEntries = validationResult.Items
                .Where(i => !string.IsNullOrWhiteSpace(i.StockId))
                .GroupBy(i => i.ItemId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToArray();

            if (duplicateStockEntries.Length > 0)
            {
                _logger.LogWarning(
                    "Checkout validation returned duplicate stock rows for ItemIds: {ItemIds}. First stock row will be used.",
                    string.Join(", ", duplicateStockEntries));
            }

            stockLookup = validationResult.Items
                .Where(i => !string.IsNullOrWhiteSpace(i.StockId))
                .GroupBy(i => i.ItemId)
                .ToDictionary(g => g.Key, g => g.First().StockId!, EqualityComparer<Guid>.Default);
        }

        // Step 0.9: Validate delivery/payment method compatibility (stub)
        // In real implementation, check if delivery/payment method is compatible with address/items
        if (basket.DeliveryMethod is null)
            throw new BadRequestException("Delivery method is required for checkout.", "DeliveryMethodRequired");
        if (basket.PaymentMethod is null)
            throw new BadRequestException("Payment method is required for checkout.", "PaymentMethodRequired");

        // Step 0.10: Rollback and error logging improvements
        // Already handled below for order creation failure

        // Step 0.11: Basket cleanup after checkout (create new basket for user)
        // After successful checkout, create a new active basket for user (stub)
        // ...existing code...

        // Step 1: Stock and price validation completed via CheckoutValidate (already done above)

        // Step 2: Calculate totals from validated items (only valid items)
        var totalAmount = validItems.Sum(i => i.NetPrice ?? 0m);
        var taxAmountTotal = validItems.Sum(i => i.TaxAmount ?? 0);
        ApplyValidatedBasketTotals(basket, validItems, totalAmount, taxAmountTotal);

        // Step 3: Lock basket
        basket.Status = BasketStatus.Locked;
        basket.UpdatedAt = DateTimeOffset.UtcNow;
        await PersistBasketUpdateOrThrowConflictAsync(
            basket,
            "BasketPersistenceConflict",
            "Basket state could not be synchronized. Please refresh and try again.",
            cancellationToken).ConfigureAwait(false);

        var paymentStarted = false;

        async Task TryCreateFreshActiveBasketAsync()
        {
            try
            {
                await _repository.AddAsync(new Basket
                {
                    Id = Guid.NewGuid(),
                    UserId = basket.UserId,
                    Status = BasketStatus.Active,
                    DeliveryMethod = DeliveryMethodType.PayInStore,
                    PaymentMethod = Domain.Entities.PaymentMethod.PayInStore,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                }, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // Order may already be created successfully; basket recreation failure must not fail checkout response.
                _logger.LogWarning(ex, "Checkout completed but fresh active basket creation failed for user {UserId}.", basket.UserId);
            }
        }

        try
        {
            var customerId = resolvedCustomerId;
            if (string.IsNullOrWhiteSpace(customerId))
            {
                customerId = await _customerService
                    .GetCustomerIdByPhoneAsync(request.PhoneNumber ?? string.Empty, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new BadRequestException("CustomerId could not be resolved for current user.", "CustomerNotFound");
            }

            // Step 4: Create order in OrderService (only valid items)
            var orderItems = validItems
                .Select(i => new CreateOrderItemRequest(
                    i.ItemId.ToString(),
                    null, // TracingId
                    stockLookup.TryGetValue(i.ItemId, out var stockId)
                        ? stockId
                        : null,
                    (double)i.Quantity,
                    null, // SecondaryQuantity
                    (double)(i.UnitPrice ?? 0m),
                    (double)(i.NetPrice ?? 0m),
                    0, // Discount
                    null, // Tax
                    null, // Duty
                    null, // Addition
                    (double)(i.NetPrice ?? 0m)))
                .ToArray();

            var createOrderRequest = new CreateOrderRequest(
                request.UserId,
                basket.Id,
                customerId,
                currencyId,
                saleTypeId,
                basket.AddressId?.ToString(),
                (int)request.DeliveryMethod,
                (int)request.PaymentMethod,
                totalAmount,
                orderItems);

            var orderResult = await _orderService.CreateOrderAsync(createOrderRequest, cancellationToken).ConfigureAwait(false);

            if (!orderResult.Success)
            {
                _logger.LogError("Failed to create order: {Error}", orderResult.ErrorMessage);
                if (orderResult.StatusCode == StatusCodes.Status400BadRequest)
                {
                    var resolvedCode = ResolveOrderCreateErrorCode(orderResult.ErrorCode, orderResult.ErrorMessage);
                    throw new BadRequestException(orderResult.ErrorMessage ?? "ثبت سفارش ناموفق بود.", resolvedCode);
                }

                throw new ExternalServiceException($"Failed to create order: {orderResult.ErrorMessage}");
            }
            // Step 5: Handle payment based on payment method
            if (request.PaymentMethod == (int)Domain.Entities.PaymentMethod.PayInStore)
            {
                // Step 6: Mark basket as checked out
                basket.Status = BasketStatus.CheckedOut;
                basket.UpdatedAt = DateTimeOffset.UtcNow;
                await PersistBasketUpdateOrThrowConflictAsync(
                    basket,
                    "BasketPersistenceConflict",
                    "Basket state could not be synchronized. Please refresh and try again.",
                    cancellationToken).ConfigureAwait(false);

                // Step 7: Create new basket for user (basket cleanup)
                await TryCreateFreshActiveBasketAsync().ConfigureAwait(false);

                // PayInStore: No payment gateway needed, no invoice created
                // Just return order information
                _logger.LogInformation("PayInStore checkout completed for Order {OrderId}", orderResult.OrderId);
                
                return new BasketCheckoutResultDto(
                    basket.Id,
                    Guid.TryParse(orderResult.OrderId, out var orderId) ? orderId : null,
                    null); // No redirect URL for PayInStore
            }
            else
            {
                // Online Payment: Start payment transaction
                var startPaymentRequest = new StartPaymentRequest(
                    orderResult.OrderId,
                    null, // InvoiceId - will be created after payment verification
                    totalAmount,
                    request.PaymentMethod,
                    request.ReturnUrl,
                    request.CallbackUrl);

                var paymentResult = await _paymentService.StartPaymentAsync(startPaymentRequest, cancellationToken).ConfigureAwait(false);

                if (!paymentResult.Success)
                {
                    _logger.LogError("Failed to start payment for Order {OrderId}: {Error}", orderResult.OrderId, paymentResult.ErrorMessage);
                    throw new ExternalServiceException($"Failed to start payment: {paymentResult.ErrorMessage}");
                }

                paymentStarted = true;

                // Step 6: Mark basket as checked out
                basket.Status = BasketStatus.CheckedOut;
                basket.UpdatedAt = DateTimeOffset.UtcNow;
                await PersistBasketUpdateOrThrowConflictAsync(
                    basket,
                    "BasketPersistenceConflict",
                    "Basket state could not be synchronized. Please refresh and try again.",
                    cancellationToken).ConfigureAwait(false);

                // Step 7: Create new basket for user (basket cleanup)
                await TryCreateFreshActiveBasketAsync().ConfigureAwait(false);

                _logger.LogInformation("Online payment started for Order {OrderId}, Payment {PaymentId}", orderResult.OrderId, paymentResult.PaymentId);

                return new BasketCheckoutResultDto(
                    basket.Id,
                    Guid.TryParse(orderResult.OrderId, out var orderId) ? orderId : null,
                    paymentResult.RedirectUrl);
            }
        }
        catch
        {
            // Ensure basket does not remain locked when checkout fails mid-flight.
            // A failed gateway start must not strand the basket in Locked. OrderService
            // deduplicates by BasketId, so a retry reuses the quotation instead of
            // creating a second order. Once payment has started, keep the lock so a
            // retry cannot race the existing gateway transaction.
            if (basket.Status == BasketStatus.Locked && !paymentStarted)
            {
                try
                {
                    basket.Status = BasketStatus.Active;
                    basket.UpdatedAt = DateTimeOffset.UtcNow;
                    using var rollbackTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    await _repository.UpdateAsync(basket, rollbackTimeout.Token).ConfigureAwait(false);
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(rollbackEx, "Failed to rollback basket {BasketId} status from Locked to Active.", basket.Id);
                }
            }
            throw;
        }
    }

    private static string ResolveOrderCreateErrorCode(string? upstreamErrorCode, string? upstreamMessage)
    {
        if (!string.IsNullOrWhiteSpace(upstreamErrorCode))
        {
            return upstreamErrorCode;
        }

        var message = upstreamMessage ?? string.Empty;
        if (message.Contains("وضعیت حساب خرید مشتری معتبر نیست", StringComparison.OrdinalIgnoreCase))
        {
            return "CustomerPurchaseStatusInvalid";
        }

        return "OrderCreateFailed";
    }

    private static string[] BuildMaxQuantityAdjustmentMessages(IReadOnlyCollection<BasketItem> overLimitItems)
    {
        return overLimitItems
            .Where(item => item.MaxQuantity.HasValue)
            .Select(item => $"Item {item.ItemId}: requested {Convert.ToInt32(item.Quantity)}, available {Convert.ToInt32(item.MaxQuantity!.Value)}")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string[] BuildValidationAdjustmentMessages(
        IReadOnlyCollection<BasketItem> validItems,
        CheckoutValidationResult validationResult)
    {
        var lookup = validationResult.Items
            .GroupBy(item => item.ItemId)
            .ToDictionary(group => group.Key, group => group.First());

        return validItems
            .Where(item => lookup.TryGetValue(item.ItemId, out var validated) &&
                           (!validated.IsAvailable || validated.AvailableQty <= 0 || validated.AvailableQty < Convert.ToInt32(item.Quantity)))
            .Select(item =>
            {
                var validated = lookup[item.ItemId];
                var title = string.IsNullOrWhiteSpace(item.TitleSnapshot)
                    ? "این کالا"
                    : item.TitleSnapshot.Replace("*", string.Empty).Trim();
                if (!validated.IsAvailable &&
                    validated.AvailableQty >= Convert.ToInt32(item.Quantity))
                {
                    return $"{title}: موجودی کالا کمتر از حداقل قابل فروش است و فعلاً امکان خرید آن وجود ندارد.";
                }

                return $"{title}: تعداد درخواستی {Convert.ToInt32(item.Quantity)} عدد است، اما موجودی فعلی {Math.Max(0, validated.AvailableQty)} عدد است.";
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string BuildHumanValidationMessage(string[] adjustmentMessages, string fallback)
    {
        if (adjustmentMessages.Length > 0)
        {
            return "موجودی بعضی از کالاهای سبد خرید تغییر کرده است. تعداد کالاها اصلاح شد؛ لطفاً سبد خرید را بررسی و دوباره تلاش کنید. " +
                   string.Join(" ", adjustmentMessages);
        }

        return "اطلاعات یکی از کالاهای سبد خرید تغییر کرده است. لطفاً سبد را تازه‌سازی کرده و دوباره تلاش کنید.";
    }

    private static bool IsCatalogValidationUnavailable(
        IReadOnlyCollection<BasketItem> validItems,
        CheckoutValidationResult validationResult)
    {
        if (validationResult.IsValid)
        {
            return false;
        }

        if (validationResult.Errors.Count == 0)
        {
            return true;
        }

        var requestedItemIds = validItems
            .Select(item => item.ItemId)
            .Distinct()
            .ToArray();

        if (requestedItemIds.Length == 0)
        {
            return true;
        }

        var groupedItems = validationResult.Items
            .GroupBy(item => item.ItemId)
            .ToDictionary(group => group.Key, group => group.ToArray());

        if (groupedItems.Count < requestedItemIds.Length)
        {
            return true;
        }

        if (requestedItemIds.Any(itemId => !groupedItems.ContainsKey(itemId)))
        {
            return true;
        }

        if (groupedItems.Values.Any(HasInconsistentValidationRows))
        {
            return true;
        }

        return validationResult.Errors.Any(error =>
            error.Contains("Failed to communicate with CatalogService", StringComparison.OrdinalIgnoreCase) ||
            error.Contains("Invalid response from CatalogService", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsCatalogPricingUnavailable(
        IReadOnlyCollection<PriceRequest> requestedPrices,
        IReadOnlyCollection<ResolvedPrice> priceResults)
    {
        if (requestedPrices.Count == 0)
        {
            return false;
        }

        if (priceResults.Count == 0)
        {
            return true;
        }

        string BuildPriceKey(string itemId, string? unitId) => $"{itemId}|{unitId ?? string.Empty}";

        var requestedKeys = requestedPrices
            .Select(price => BuildPriceKey(price.ItemId, price.UnitId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var groupedResults = priceResults
            .GroupBy(result => BuildPriceKey(result.ItemId, result.UnitId), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);

        if (groupedResults.Count < requestedKeys.Length)
        {
            return true;
        }

        if (requestedKeys.Any(key => !groupedResults.ContainsKey(key)))
        {
            return true;
        }

        if (groupedResults.Values.Any(HasInconsistentPriceRows))
        {
            return true;
        }

        return priceResults.All(result =>
            !result.Found &&
            !result.Fee.HasValue &&
            string.IsNullOrWhiteSpace(result.CurrencyId));
    }

    private static bool HasInconsistentValidationRows(IReadOnlyCollection<CheckoutItemResult> rows)
    {
        if (rows.Count <= 1)
        {
            return false;
        }

        var first = rows.First();
        return rows.Any(row =>
            row.IsAvailable != first.IsAvailable ||
            row.AvailableQty != first.AvailableQty ||
            row.UnitPrice != first.UnitPrice ||
            row.TaxAmount != first.TaxAmount ||
            !string.Equals(row.StockId ?? string.Empty, first.StockId ?? string.Empty, StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasInconsistentPriceRows(IReadOnlyCollection<ResolvedPrice> rows)
    {
        if (rows.Count <= 1)
        {
            return false;
        }

        var first = rows.First();
        return rows.Any(row =>
            row.Found != first.Found ||
            row.Fee != first.Fee ||
            !string.Equals(row.CurrencyId ?? string.Empty, first.CurrencyId ?? string.Empty, StringComparison.OrdinalIgnoreCase));
    }

    private static void ApplyValidatedBasketTotals(
        Basket basket,
        IReadOnlyCollection<BasketItem> validItems,
        decimal totalAmount,
        decimal taxAmountTotal)
    {
        basket.TotalPrice = totalAmount;
        basket.TaxAmount = taxAmountTotal;
        basket.DiscountAmount = validItems.Sum(i =>
            (i.UnitPrice ?? 0m) * (i.DiscountPercent ?? 0m) / 100m * i.Quantity);
    }

    private async Task ApplyMaxQuantityAdjustmentsAsync(
        Basket basket,
        IReadOnlyCollection<BasketItem> overLimitItems,
        CancellationToken cancellationToken)
    {
        var changed = false;
        foreach (var item in overLimitItems)
        {
            if (!item.MaxQuantity.HasValue)
            {
                continue;
            }

            var allowed = item.MaxQuantity.Value;
            if (allowed < 0)
            {
                allowed = 0;
            }

            if (item.Quantity <= allowed)
            {
                continue;
            }

            item.Quantity = allowed;
            if (item.UnitPrice.HasValue)
            {
                item.NetPrice = item.UnitPrice.Value * item.Quantity;
            }

            changed = true;
        }

        if (!BasketCleanup.RemoveInvalidItems(basket) && !changed)
        {
            return;
        }

        basket.UpdatedAt = DateTimeOffset.UtcNow;
        await PersistBasketUpdateOrThrowConflictAsync(
            basket,
            "BasketPersistenceConflict",
            "Basket state could not be synchronized. Please refresh and try again.",
            cancellationToken).ConfigureAwait(false);
    }

    private async Task ApplyValidationAdjustmentsAsync(
        Basket basket,
        IReadOnlyCollection<BasketItem> validItems,
        CheckoutValidationResult validationResult,
        CancellationToken cancellationToken)
    {
        var validationLookup = validationResult.Items
            .GroupBy(item => item.ItemId)
            .ToDictionary(group => group.Key, group => group.First());

        var changed = false;
        foreach (var item in validItems.ToList())
        {
            if (!validationLookup.TryGetValue(item.ItemId, out var validatedItem))
            {
                continue;
            }

            if (!validatedItem.IsAvailable || validatedItem.AvailableQty <= 0)
            {
                basket.Items.Remove(item);
                changed = true;
                continue;
            }

            var availableQuantity = Convert.ToDecimal(validatedItem.AvailableQty);
            if (availableQuantity < item.Quantity)
            {
                item.Quantity = availableQuantity;
                changed = true;
            }

            item.UnitPrice = validatedItem.UnitPrice;
            item.TaxAmount = validatedItem.TaxAmount;
            item.NetPrice = validatedItem.UnitPrice * item.Quantity;
        }

        if (!BasketCleanup.RemoveInvalidItems(basket) && !changed)
        {
            return;
        }

        basket.UpdatedAt = DateTimeOffset.UtcNow;
        await PersistBasketUpdateOrThrowConflictAsync(
            basket,
            "BasketPersistenceConflict",
            "Basket state could not be synchronized. Please refresh and try again.",
            cancellationToken).ConfigureAwait(false);
    }

    private async Task PersistBasketUpdateOrThrowConflictAsync(
        Basket basket,
        string conflictCode,
        string conflictMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsRecoverablePersistenceConflict(ex))
        {
            _logger.LogWarning(ex,
                "Recoverable checkout persistence conflict for basket {BasketId}. Returning deterministic conflict {ConflictCode}.",
                basket.Id,
                conflictCode);

            throw new ConflictException(conflictMessage, conflictCode);
        }
    }

    private static bool IsRecoverablePersistenceConflict(Exception ex)
    {
        var text = ex.ToString();
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (text.Contains("UX_BasketItems_Basket_Item_SaleType_Unit", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Contains("duplicate key value violates unique constraint", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Contains("DbUpdateConcurrencyException", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Contains("expected to affect 1 row(s), but actually affected 0 row(s)", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
