using System.Linq;
using System.Text.Json;
using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Helpers;
using BasketService.Application.Features.Baskets.Mappers;
using BasketService.Domain.Entities;
using BasketService.Domain.Enums;
using BasketService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BasketService.Application.Features.Baskets.Commands.MergeGuestBasket;

public sealed class MergeGuestBasketCommandHandler : IRequestHandler<MergeGuestBasketCommand, BasketDto>
{
    private readonly IBasketRepository _repository;
    private readonly ICatalogService _catalogService;
    private readonly ILogger<MergeGuestBasketCommandHandler> _logger;

    public MergeGuestBasketCommandHandler(
        IBasketRepository repository,
        ICatalogService catalogService,
        ILogger<MergeGuestBasketCommandHandler> logger)
    {
        _repository = repository;
        _catalogService = catalogService;
        _logger = logger;
    }

    public async Task<BasketDto> Handle(MergeGuestBasketCommand request, CancellationToken cancellationToken)
    {
        var normalizedGuestItems = request.GuestBasketItems
            .Where(item => item.ItemId != Guid.Empty && item.Quantity > 0)
            .ToList();

        var invalidGuestItemsCount = request.GuestBasketItems.Count - normalizedGuestItems.Count;
        if (invalidGuestItemsCount > 0)
        {
            _logger.LogWarning("Skipping {InvalidCount} invalid guest basket items.", invalidGuestItemsCount);
        }

        var validGuestItems = normalizedGuestItems
            .GroupBy(x => new { x.ItemId, x.SaleTypeId, x.UnitId })
            .Select(g =>
            {
                var maxQty = g.Max(i => i.Quantity);
                return new GuestBasketItemRequest(g.Key.ItemId, g.Key.SaleTypeId, g.Key.UnitId, maxQty);
            })
            .ToList();

        var dedupedGuestItemsCount = normalizedGuestItems.Count - validGuestItems.Count;
        if (dedupedGuestItemsCount > 0)
        {
            _logger.LogInformation("Deduped {DedupedCount} duplicate guest basket items.", dedupedGuestItemsCount);
        }

        _logger.LogInformation("Starting guest basket merge for user {UserId} with {ItemCount} items",
            request.UserId, validGuestItems.Count);

        // Get or create user basket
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
            // Create a fresh Active basket so merge works after login.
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

        var removedInvalidItems = BasketCleanup.RemoveInvalidItems(basket);
        var mergedDuplicateItems = BasketCleanup.MergeDuplicateItems(basket);
        if (removedInvalidItems || mergedDuplicateItems)
        {
            _logger.LogWarning(
                "Basket cleanup applied before merge for user {UserId} (invalidRemoved: {InvalidRemoved}, duplicatesMerged: {DuplicatesMerged})",
                request.UserId,
                removedInvalidItems,
                mergedDuplicateItems);
        }

        // Validate and merge each guest item
        var mergedCount = 0;
        var skippedCount = 0;
        var noOpCount = 0;
        var expectedMergedQuantities = new Dictionary<string, decimal>(StringComparer.Ordinal);

        // Determine which items actually need work (retry-safe: if server already has >= qty, no-op)
        var candidates = validGuestItems
            .Select(guestItem =>
            {
                var existing = basket.Items.FirstOrDefault(i =>
                    i.ItemId == guestItem.ItemId &&
                    i.SaleTypeId == guestItem.SaleTypeId &&
                    i.UnitId == guestItem.UnitId);

                return new
                {
                    Guest = guestItem,
                    Existing = existing,
                    NeedsUpdate = existing is null || existing.Quantity < guestItem.Quantity
                };
            })
            .ToList();

        noOpCount = candidates.Count(c => !c.NeedsUpdate);

        var toProcess = candidates.Where(c => c.NeedsUpdate).ToList();

        // Fast-path optimization:
        // If the item already exists on the server and has a usable snapshot + unit price,
        // we can set the quantity without calling CatalogService again.
        // Checkout will still re-validate (bulk) before creating an order.
        var fastPath = toProcess
            .Where(c =>
                c.Existing is not null &&
                c.Existing.UnitPrice.HasValue &&
                !string.IsNullOrWhiteSpace(c.Existing.ProductSnapshot) &&
                !string.IsNullOrWhiteSpace(c.Existing.TitleSnapshot))
            .ToList();

        foreach (var c in fastPath)
        {
            var existing = c.Existing!;
            existing.Quantity = c.Guest.Quantity;
            existing.NetPrice = existing.UnitPrice.HasValue ? existing.UnitPrice.Value * existing.Quantity : null;
            expectedMergedQuantities[BasketItemKey(c.Guest.ItemId, c.Guest.SaleTypeId, c.Guest.UnitId)] = c.Guest.Quantity;
            mergedCount++;
        }

        var slowPath = toProcess.Where(c => !fastPath.Contains(c)).ToList();

        // Batch resolve prices for all sale-type items
        static string PriceKey(Guid itemId, Guid saleTypeId, Guid? unitId)
            => $"{saleTypeId:D}:{itemId:D}:{(unitId.HasValue ? unitId.Value.ToString("D") : "-")}";

        var priceRequests = slowPath
            .Where(c => c.Guest.SaleTypeId.HasValue)
            .Select(c => new PriceRequest(
                c.Guest.SaleTypeId!.Value.ToString(),
                c.Guest.ItemId.ToString(),
                c.Guest.UnitId?.ToString()))
            .Distinct()
            .ToList();

        var pricesByKey = new Dictionary<string, ResolvedPrice>(StringComparer.Ordinal);
        if (priceRequests.Count > 0)
        {
            var resolved = await _catalogService.ResolvePricesAsync(priceRequests, cancellationToken).ConfigureAwait(false);
            foreach (var r in resolved)
            {
                if (Guid.TryParse(r.ItemId, out var itemId) && Guid.TryParse(r.SaleTypeId, out var saleTypeId))
                {
                    var unitId = Guid.TryParse(r.UnitId, out var u) ? u : (Guid?)null;
                    pricesByKey[PriceKey(itemId, saleTypeId, unitId)] = r;
                }
            }
        }

        foreach (var c in slowPath)
        {
            var guestItem = c.Guest;
            var existing = c.Existing;

            try
            {
                decimal? unitPrice = null;
                ProductInfo? productInfo = null;

                if (guestItem.SaleTypeId.HasValue)
                {
                    var key = PriceKey(guestItem.ItemId, guestItem.SaleTypeId.Value, guestItem.UnitId);
                    if (!pricesByKey.TryGetValue(key, out var resolved) || !resolved.Found || !resolved.Fee.HasValue || resolved.Fee.Value <= 0)
                    {
                        _logger.LogWarning(
                            "Skipping guest item {ItemId} - price not found for SaleTypeId {SaleTypeId}",
                            guestItem.ItemId, guestItem.SaleTypeId);
                        skippedCount++;
                        continue;
                    }
                    unitPrice = resolved.Fee.Value;
                }
                else if (existing?.UnitPrice is > 0)
                {
                    unitPrice = existing.UnitPrice;
                }
                else
                {
                    // Fallback to single-item product fetch only when no price context exists in request/item.
                    productInfo = await _catalogService.GetProductAsync(guestItem.ItemId.ToString(), cancellationToken).ConfigureAwait(false);
                    if (productInfo?.Price is > 0)
                    {
                        unitPrice = productInfo.Price.Value;
                    }
                }

                if (!unitPrice.HasValue || unitPrice.Value <= 0)
                {
                    _logger.LogWarning("Skipping guest item {ItemId} - no price available", guestItem.ItemId);
                    skippedCount++;
                    continue;
                }

                // Performance-critical path:
                // For new merge rows WITH SaleTypeId, avoid per-item Product API calls (N+1) because they can timeout on large carts.
                // Checkout re-validates stock/price/tax from Catalog in bulk, so merge only needs minimum safe data.
                // But when SaleTypeId is missing and item is new, we still need one Product fetch to resolve base price.
                if (productInfo is null &&
                    (
                        (!guestItem.SaleTypeId.HasValue && existing is null) ||
                        (existing is not null &&
                         (string.IsNullOrWhiteSpace(existing.TitleSnapshot) ||
                          string.IsNullOrWhiteSpace(existing.ProductSnapshot) ||
                          !existing.MaxQuantity.HasValue))
                    ))
                {
                    productInfo = await _catalogService.GetProductAsync(guestItem.ItemId.ToString(), cancellationToken).ConfigureAwait(false);
                }

                var titleSnapshot = productInfo?.Title ?? existing?.TitleSnapshot ?? "کالا";
                var imageUrl = productInfo?.ImageUrl ?? existing?.ImageUrlSnapshot;
                var productSnapshot = productInfo is null
                    ? existing?.ProductSnapshot
                    : JsonSerializer.Serialize(productInfo);

                decimal? taxAmount = existing?.TaxAmount;
                if (productInfo?.TaxRate.HasValue == true && productInfo.TaxRate.Value > 0)
                {
                    taxAmount = unitPrice.Value * (productInfo.TaxRate.Value / 100);
                }

                decimal? maxQuantity = existing?.MaxQuantity;
                if (productInfo?.Stock.HasValue == true && productInfo.Stock.Value > 0)
                {
                    maxQuantity = decimal.Floor(productInfo.Stock.Value);
                }

                if (existing is not null)
                {
                    if (maxQuantity.HasValue && guestItem.Quantity > maxQuantity.Value)
                    {
                        _logger.LogWarning(
                            "Skipping guest item {ItemId} - requested quantity {RequestedQty} is greater than available {AvailableQty}",
                            guestItem.ItemId, guestItem.Quantity, maxQuantity.Value);
                        skippedCount++;
                        continue;
                    }

                    existing.Quantity = guestItem.Quantity;
                    existing.UnitPrice = unitPrice ?? existing.UnitPrice;
                    existing.TaxAmount = taxAmount ?? existing.TaxAmount;
                    existing.NetPrice = existing.UnitPrice.HasValue ? existing.UnitPrice.Value * existing.Quantity : null;
                    existing.TitleSnapshot = titleSnapshot;
                    existing.ImageUrlSnapshot = imageUrl;
                    existing.ImageUrl = imageUrl;
                    existing.ProductSnapshot = productSnapshot;
                    existing.MaxQuantity = maxQuantity ?? existing.MaxQuantity;
                }
                else
                {
                    if (maxQuantity.HasValue && guestItem.Quantity > maxQuantity.Value)
                    {
                        _logger.LogWarning(
                            "Skipping guest item {ItemId} - requested quantity {RequestedQty} is greater than available {AvailableQty}",
                            guestItem.ItemId, guestItem.Quantity, maxQuantity.Value);
                        skippedCount++;
                        continue;
                    }

                    basket.Items.Add(new BasketItem
                    {
                        Id = Guid.NewGuid(),
                        BasketId = basket.Id,
                        ItemId = guestItem.ItemId,
                        SaleTypeId = guestItem.SaleTypeId,
                        UnitId = guestItem.UnitId,
                        Quantity = guestItem.Quantity,
                        UnitPrice = unitPrice,
                        NetPrice = unitPrice.Value * guestItem.Quantity,
                        TitleSnapshot = titleSnapshot,
                        ImageUrlSnapshot = imageUrl,
                        ImageUrl = imageUrl,
                        ProductSnapshot = productSnapshot,
                        DiscountPercent = null,
                        TaxAmount = taxAmount,
                        MaxQuantity = maxQuantity
                    });
                }

                mergedCount++;
                expectedMergedQuantities[BasketItemKey(guestItem.ItemId, guestItem.SaleTypeId, guestItem.UnitId)] = guestItem.Quantity;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing guest item {ItemId} - skipping", guestItem.ItemId);
                skippedCount++;
            }
        }

        if (mergedCount > 0 || removedInvalidItems || mergedDuplicateItems)
        {
            basket.UpdatedAt = DateTimeOffset.UtcNow;
            try
            {
                await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogWarning(ex,
                    "Merge request canceled while persisting basket for user {UserId}.",
                    request.UserId);
                throw;
            }
            catch (Exception ex) when (IsRecoverablePersistenceConflict(ex))
            {
                // Concurrent merge/add on another request can violate the unique composite key.
                // Merge is idempotent (set-quantity), so return latest basket instead of bubbling 500.
                _logger.LogWarning(ex,
                    "Detected basket item unique-key race during merge for user {UserId}. Reloading latest basket.",
                    request.UserId);

                var latestBasket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false);
                if (latestBasket is not null)
                {
                    var cleanedInvalidAfterRace = BasketCleanup.RemoveInvalidItems(latestBasket);
                    var mergedDuplicateAfterRace = BasketCleanup.MergeDuplicateItems(latestBasket);
                    if (cleanedInvalidAfterRace || mergedDuplicateAfterRace)
                    {
                        _logger.LogWarning(
                            "Basket cleanup applied after merge-race for user {UserId} (invalidRemoved: {InvalidRemoved}, duplicatesMerged: {DuplicatesMerged})",
                            request.UserId,
                            cleanedInvalidAfterRace,
                            mergedDuplicateAfterRace);
                        latestBasket.UpdatedAt = DateTimeOffset.UtcNow;
                        try
                        {
                            await _repository.UpdateAsync(latestBasket, cancellationToken).ConfigureAwait(false);
                        }
                        catch (Exception retryEx) when (IsRecoverablePersistenceConflict(retryEx))
                        {
                            _logger.LogWarning(retryEx,
                                "Persistence conflict while saving cleaned basket after merge-race for user {UserId}. Latest state will be verified.",
                                request.UserId);
                        }
                    }

                    basket = latestBasket;
                }
            }
        }

        if (expectedMergedQuantities.Count > 0)
        {
            basket = await EnsureMergedItemsPersistedAsync(
                request.UserId,
                expectedMergedQuantities,
                cancellationToken).ConfigureAwait(false);
        }

        _logger.LogInformation(
            "Guest basket merge completed for user {UserId} - merged: {MergedCount}, noop: {NoOpCount}, skipped: {SkippedCount}",
            request.UserId, mergedCount, noOpCount, skippedCount);

        // Build response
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

    private static string BasketItemKey(Guid itemId, Guid? saleTypeId, Guid? unitId)
        => $"{itemId:D}|{(saleTypeId.HasValue ? saleTypeId.Value.ToString("D") : "-")}|{(unitId.HasValue ? unitId.Value.ToString("D") : "-")}";

    private async Task<Basket> EnsureMergedItemsPersistedAsync(
        string userId,
        IReadOnlyDictionary<string, decimal> expectedMergedQuantities,
        CancellationToken cancellationToken)
    {
        var latestBasket = await _repository.GetByUserIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (latestBasket is null)
        {
            throw new ConflictException(
                "Basket synchronization was not completed. Please refresh and retry.",
                "BasketMergePersistenceConflict");
        }

        var pendingKeys = new HashSet<string>(expectedMergedQuantities.Keys, StringComparer.Ordinal);
        foreach (var item in latestBasket.Items)
        {
            var key = BasketItemKey(item.ItemId, item.SaleTypeId, item.UnitId);
            if (!expectedMergedQuantities.TryGetValue(key, out var expectedQuantity))
            {
                continue;
            }

            if (item.Quantity >= expectedQuantity)
            {
                pendingKeys.Remove(key);
            }
        }

        if (pendingKeys.Count > 0)
        {
            throw new ConflictException(
                "Basket synchronization was not completed. Please refresh and retry.",
                "BasketMergePersistenceConflict");
        }

        return latestBasket;
    }
}
