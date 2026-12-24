using System.Text.Json;
using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Helpers;
using BasketService.Application.Features.Baskets.Mappers;
using BasketService.Domain.Entities;
using BasketService.Domain.Ports;
using BasketService.Domain.Enums;
using ErrorHandling.Core.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BasketService.Application.Features.Baskets.Commands.AddItem;

public sealed class AddBasketItemCommandHandler : IRequestHandler<AddBasketItemCommand, BasketDto>
{
    private readonly IBasketRepository _repository;
    private readonly ICatalogService _catalogService;
    private readonly ILogger<AddBasketItemCommandHandler> _logger;

    public AddBasketItemCommandHandler(
        IBasketRepository repository,
        ICatalogService catalogService,
        ILogger<AddBasketItemCommandHandler> logger)
    {
        _repository = repository;
        _catalogService = catalogService;
        _logger = logger;
    }

    public async Task<BasketDto> Handle(AddBasketItemCommand request, CancellationToken cancellationToken)
    {
        if (request.ItemId == Guid.Empty)
        {
            throw new BadRequestException("ItemId is required.", "InvalidItemId");
        }

        var basket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
                     ?? await _repository.AddAsync(new Basket
                     {
                         Id = Guid.NewGuid(),
                         UserId = request.UserId,
                         Status = BasketStatus.Active,
                         DeliveryMethod = DeliveryMethodType.PayInStore,
                         PaymentMethod = PaymentMethod.PayInStore,
                         CreatedAt = DateTimeOffset.UtcNow,
                         UpdatedAt = DateTimeOffset.UtcNow
                     }, cancellationToken).ConfigureAwait(false);

        await BasketCheckoutLockRecovery.EnsureNotLockedAsync(
            _repository,
            basket,
            "BasketMutationInProgress",
            "یک عملیات دیگر روی سبد خرید در حال انجام است. لطفاً چند لحظه بعد دوباره تلاش کنید.",
            cancellationToken).ConfigureAwait(false);

        if (basket.Status != BasketStatus.Active)
        {
            // Recover from legacy/incorrect basket selection (e.g., returning CheckedOut basket).
            // Create a fresh Active basket so the user can continue shopping.
            basket = await _repository.AddAsync(new Basket
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Status = BasketStatus.Active,
                DeliveryMethod = DeliveryMethodType.PayInStore,
                PaymentMethod = PaymentMethod.PayInStore,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            }, cancellationToken).ConfigureAwait(false);
        }

        var cleanedInvalidItems = BasketCleanup.RemoveInvalidItems(basket);
        var mergedDuplicateItems = BasketCleanup.MergeDuplicateItems(basket);
        if (cleanedInvalidItems || mergedDuplicateItems)
        {
            basket.UpdatedAt = DateTimeOffset.UtcNow;
            await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
        }

        var existing = basket.Items.FirstOrDefault(i =>
            i.ItemId == request.ItemId &&
            i.SaleTypeId == request.SaleTypeId &&
            i.UnitId == request.UnitId);

        // Set Quantity semantics:
        // - quantity <= 0 means remove the item (if it exists).
        // - otherwise set the final quantity to the requested value (not increment).
        if (request.Quantity <= 0)
        {
            if (existing is not null)
            {
                basket.Items.Remove(existing);
                basket.UpdatedAt = DateTimeOffset.UtcNow;
                await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
                basket = await EnsurePersistedStateAsync(
                    request.UserId,
                    request.ItemId,
                    request.SaleTypeId,
                    request.UnitId,
                    request.Quantity,
                    cancellationToken).ConfigureAwait(false);
            }

            var totalPriceRemoved = basket.Items.Sum(i => i.NetPrice ?? 0);
            var discountAmountRemoved = basket.Items.Sum(i => (i.UnitPrice ?? 0) * (i.DiscountPercent ?? 0) / 100 * i.Quantity);
            var taxAmountTotalRemoved = basket.Items.Sum(i => i.TaxAmount ?? 0);
            var itemsRemoved = basket.Items.Select(i => i.ToDto()).ToArray();

            return new BasketDto(
                basket.Id,
                basket.Status,
                basket.UserId,
                basket.CouponCode,
                basket.AddressId,
                basket.DeliveryMethod,
                basket.PaymentMethod,
                basket.CreatedAt,
                basket.UpdatedAt,
                totalPriceRemoved,
                discountAmountRemoved,
                taxAmountTotalRemoved,
                basket.ShippingCost,
                basket.Currency,
                basket.IsGuest,
                itemsRemoved);
        }

        // Fast path for existing basket rows: avoid extra Catalog calls on every increment.
        // Keep server response snappy for logged-in users while still enforcing known max quantity.
        if (existing is not null && existing.UnitPrice.HasValue && existing.UnitPrice.Value > 0)
        {
            var newQuantityFast = request.Quantity;
            if (existing.MaxQuantity.HasValue && newQuantityFast > existing.MaxQuantity.Value)
                throw new BadRequestException($"Quantity exceeds allowed maximum for item {request.ItemId}", "MaxQuantityExceeded");

            existing.Quantity = newQuantityFast;
            existing.NetPrice = existing.UnitPrice.Value * existing.Quantity;
            basket.UpdatedAt = DateTimeOffset.UtcNow;
            await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
            basket = await EnsurePersistedStateAsync(
                request.UserId,
                request.ItemId,
                request.SaleTypeId,
                request.UnitId,
                request.Quantity,
                cancellationToken).ConfigureAwait(false);

            var totalPriceFast = basket.Items.Sum(i => i.NetPrice ?? 0);
            var discountAmountFast = basket.Items.Sum(i => (i.UnitPrice ?? 0) * (i.DiscountPercent ?? 0) / 100 * i.Quantity);
            var taxAmountTotalFast = basket.Items.Sum(i => i.TaxAmount ?? 0);
            var itemsFast = basket.Items.Select(i => i.ToDto()).ToArray();

            return new BasketDto(
                basket.Id,
                basket.Status,
                basket.UserId,
                basket.CouponCode,
                basket.AddressId,
                basket.DeliveryMethod,
                basket.PaymentMethod,
                basket.CreatedAt,
                basket.UpdatedAt,
                totalPriceFast,
                discountAmountFast,
                taxAmountTotalFast,
                basket.ShippingCost,
                basket.Currency,
                basket.IsGuest,
                itemsFast);
        }

        // دریافت اطلاعات آیتم از سرویس کاتالوگ
        var productInfo = await _catalogService.GetProductAsync(request.ItemId.ToString(), cancellationToken).ConfigureAwait(false);

        if (productInfo is null)
            throw new BadRequestException("Item is not available for sale.", "ItemNotAvailable");

        string? imageUrl = productInfo.ImageUrl;
        string? productSnapshot = JsonSerializer.Serialize(productInfo);
        decimal? maxQuantity = productInfo.Stock.HasValue && productInfo.Stock.Value > 0
            ? decimal.Floor(productInfo.Stock.Value)
            : null;

        // قیمت و تخفیف
        decimal? unitPrice = null;
        decimal? discountPercent = null;
        decimal? taxAmount = null;

        // Strict mode: اگر کاربر SaleTypeId انتخاب کرده، حتماً باید قیمت پیدا بشه
        if (request.SaleTypeId.HasValue)
        {
            var priceRequests = new[]
            {
                new PriceRequest(
                    request.SaleTypeId.Value.ToString(),
                    request.ItemId.ToString(),
                    request.UnitId?.ToString())
            };
            var prices = await _catalogService.ResolvePricesAsync(priceRequests, cancellationToken).ConfigureAwait(false);
            var resolved = prices.FirstOrDefault();

            if (resolved is null || !resolved.Found || !resolved.Fee.HasValue || resolved.Fee.Value <= 0)
            {
                throw new BadRequestException(
                    "قیمت برای نوع فروش و واحد انتخابی یافت نشد. لطفاً گزینه دیگری انتخاب کنید.",
                    "PriceNotFoundForSelectedSaleType");
            }

            unitPrice = resolved.Fee.Value;
        }
        else if (productInfo.Price is > 0)
        {
            // Flexible: اگر SaleType انتخاب نشده، از قیمت پایه استفاده کن
            unitPrice = productInfo.Price.Value;
        }

        // اگر هنوز قیمت نداریم، محصول قابل فروش نیست
        if (!unitPrice.HasValue || unitPrice.Value <= 0)
        {
            throw new BadRequestException(
                "قیمت این محصول در دسترس نیست.",
                "ProductPriceNotAvailable");
        }

        if (unitPrice.HasValue && productInfo.TaxRate.HasValue && productInfo.TaxRate.Value > 0)
        {
            taxAmount = unitPrice.Value * (productInfo.TaxRate.Value / 100);
        }

        var newQuantity = request.Quantity;
        if (maxQuantity.HasValue && newQuantity > maxQuantity.Value)
            throw new BadRequestException($"Quantity exceeds allowed maximum for item {request.ItemId}", "MaxQuantityExceeded");

        if (existing is null)
        {
            basket.Items.Add(new BasketItem
            {
                Id = Guid.NewGuid(),
                BasketId = basket.Id,
                ItemId = request.ItemId,
                SaleTypeId = request.SaleTypeId,
                UnitId = request.UnitId,
                Quantity = newQuantity,
                UnitPrice = unitPrice,
                NetPrice = unitPrice.HasValue ? unitPrice.Value * newQuantity : null,
                TitleSnapshot = productInfo.Title,
                ImageUrlSnapshot = imageUrl,
                ImageUrl = imageUrl,
                ProductSnapshot = productSnapshot,
                DiscountPercent = discountPercent,
                TaxAmount = taxAmount,

                MaxQuantity = maxQuantity
            });
        }
        else
        {
            existing.Quantity = newQuantity;
            existing.UnitPrice = unitPrice ?? existing.UnitPrice;
            existing.NetPrice = existing.UnitPrice.HasValue ? existing.UnitPrice.Value * existing.Quantity : null;
            existing.TitleSnapshot = productInfo.Title;
            existing.ImageUrlSnapshot = imageUrl;
            existing.ProductSnapshot = productSnapshot ?? existing.ProductSnapshot;
            existing.DiscountPercent = discountPercent ?? existing.DiscountPercent;
            existing.TaxAmount = taxAmount ?? existing.TaxAmount;
            existing.MaxQuantity = maxQuantity ?? existing.MaxQuantity;
        }

        basket.UpdatedAt = DateTimeOffset.UtcNow;
        try
        {
            await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsRecoverablePersistenceConflict(ex))
        {
            // Multi-node race: the same composite basket item may be inserted in parallel.
            // Recover by reloading latest basket and applying idempotent set-quantity semantics.
            _logger.LogWarning(ex,
                "Detected basket item unique-key race for user {UserId}, item {ItemId}. Retrying with latest basket state.",
                request.UserId, request.ItemId);

            var latestBasket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false);
            if (latestBasket is null)
            {
                throw;
            }

            var latestExisting = latestBasket.Items.FirstOrDefault(i =>
                i.ItemId == request.ItemId &&
                i.SaleTypeId == request.SaleTypeId &&
                i.UnitId == request.UnitId);

            if (latestExisting is null)
            {
                latestBasket.Items.Add(new BasketItem
                {
                    Id = Guid.NewGuid(),
                    BasketId = latestBasket.Id,
                    ItemId = request.ItemId,
                    SaleTypeId = request.SaleTypeId,
                    UnitId = request.UnitId,
                    Quantity = newQuantity,
                    UnitPrice = unitPrice,
                    NetPrice = unitPrice.HasValue ? unitPrice.Value * newQuantity : null,
                    TitleSnapshot = productInfo.Title,
                    ImageUrlSnapshot = imageUrl,
                    ImageUrl = imageUrl,
                    ProductSnapshot = productSnapshot,
                    DiscountPercent = discountPercent,
                    TaxAmount = taxAmount,
                    MaxQuantity = maxQuantity
                });
            }
            else
            {
                latestExisting.Quantity = newQuantity;
                latestExisting.UnitPrice = unitPrice ?? latestExisting.UnitPrice;
                latestExisting.NetPrice = latestExisting.UnitPrice.HasValue
                    ? latestExisting.UnitPrice.Value * latestExisting.Quantity
                    : null;
                latestExisting.TitleSnapshot = productInfo.Title;
                latestExisting.ImageUrlSnapshot = imageUrl;
                latestExisting.ImageUrl = imageUrl;
                latestExisting.ProductSnapshot = productSnapshot ?? latestExisting.ProductSnapshot;
                latestExisting.DiscountPercent = discountPercent ?? latestExisting.DiscountPercent;
                latestExisting.TaxAmount = taxAmount ?? latestExisting.TaxAmount;
                latestExisting.MaxQuantity = maxQuantity ?? latestExisting.MaxQuantity;
            }

            var cleanedInvalidItemsAfterRace = BasketCleanup.RemoveInvalidItems(latestBasket);
            var mergedDuplicateItemsAfterRace = BasketCleanup.MergeDuplicateItems(latestBasket);
            if (cleanedInvalidItemsAfterRace || mergedDuplicateItemsAfterRace)
            {
                _logger.LogWarning(
                    "Basket cleanup applied during race-recovery for user {UserId} (invalidRemoved: {InvalidRemoved}, duplicatesMerged: {DuplicatesMerged})",
                    request.UserId,
                    cleanedInvalidItemsAfterRace,
                    mergedDuplicateItemsAfterRace);
            }

            latestBasket.UpdatedAt = DateTimeOffset.UtcNow;
            try
            {
                await _repository.UpdateAsync(latestBasket, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception retryEx) when (IsRecoverablePersistenceConflict(retryEx))
            {
                _logger.LogWarning(retryEx,
                    "Persistence conflict while saving recovered basket for user {UserId}, item {ItemId}. Latest persisted state will be verified.",
                    request.UserId, request.ItemId);
            }
            basket = latestBasket;
        }

        basket = await EnsurePersistedStateAsync(
            request.UserId,
            request.ItemId,
            request.SaleTypeId,
            request.UnitId,
            request.Quantity,
            cancellationToken).ConfigureAwait(false);

        // محاسبه قیمت کل و تخفیف و ...
        var totalPrice = basket.Items.Sum(i => i.NetPrice ?? 0);
        var discountAmount = basket.Items.Sum(i => (i.UnitPrice ?? 0) * (i.DiscountPercent ?? 0) / 100 * i.Quantity);
        var taxAmountTotal = basket.Items.Sum(i => i.TaxAmount ?? 0);
        var shippingCost = basket.ShippingCost;
        var currency = basket.Currency;
        var isGuest = basket.IsGuest;

        var items = basket.Items
            .Select(i => i.ToDto())
            .ToArray();

        return new BasketDto(
            basket.Id,
            basket.Status,
            basket.UserId,
            basket.CouponCode,
            basket.AddressId,
            basket.DeliveryMethod,
            basket.PaymentMethod,
            basket.CreatedAt,
            basket.UpdatedAt,
            totalPrice,
            discountAmount,
            taxAmountTotal,
            shippingCost,
            currency,
            isGuest,
            items);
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

    private async Task<Basket> EnsurePersistedStateAsync(
        string userId,
        Guid itemId,
        Guid? saleTypeId,
        Guid? unitId,
        decimal requestedQuantity,
        CancellationToken cancellationToken)
    {
        var latestBasket = await _repository.GetByUserIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (latestBasket is null)
        {
            throw new ConflictException(
                "Basket state could not be synchronized. Please refresh and try again.",
                "BasketPersistenceConflict");
        }

        var persistedItem = latestBasket.Items.FirstOrDefault(i =>
            i.ItemId == itemId &&
            i.SaleTypeId == saleTypeId &&
            i.UnitId == unitId);

        if (requestedQuantity <= 0)
        {
            if (persistedItem is not null)
            {
                throw new ConflictException(
                    "Basket state could not be synchronized. Please refresh and try again.",
                    "BasketPersistenceConflict");
            }

            return latestBasket;
        }

        if (persistedItem is null || persistedItem.Quantity != requestedQuantity)
        {
            throw new ConflictException(
                "Basket state could not be synchronized. Please refresh and try again.",
                "BasketPersistenceConflict");
        }

        return latestBasket;
    }
}
