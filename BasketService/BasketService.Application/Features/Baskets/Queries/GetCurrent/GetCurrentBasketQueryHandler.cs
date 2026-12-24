using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Helpers;
using BasketService.Application.Features.Baskets.Mappers;
using BasketService.Application.Options.Common;
using BasketService.Domain.Entities;
using BasketService.Domain.Enums;
using BasketService.Domain.Ports;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace BasketService.Application.Features.Baskets.Queries.GetCurrent;

public sealed class GetCurrentBasketQueryHandler : IRequestHandler<GetCurrentBasketQuery, BasketDto>
{
    private readonly IBasketRepository _repository;
    private readonly BasketExpirationOptions _expirationOptions;
    private readonly ICatalogService _catalogService;
    private readonly ILogger<GetCurrentBasketQueryHandler> _logger;

    public GetCurrentBasketQueryHandler(
        IBasketRepository repository,
        IOptions<BasketExpirationOptions> expirationOptions,
        ICatalogService catalogService,
        ILogger<GetCurrentBasketQueryHandler> logger)
    {
        _repository = repository;
        _expirationOptions = expirationOptions.Value;
        _catalogService = catalogService;
        _logger = logger;
    }

    public async Task<BasketDto> Handle(GetCurrentBasketQuery request, CancellationToken cancellationToken)
    {
        var basket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false);

        // Check if basket is expired (guest only)
        if (basket is not null && basket.IsGuest)
        {
            var expirationDate = basket.CreatedAt.AddDays(_expirationOptions.GuestBasketDaysValid);
            if (DateTimeOffset.UtcNow > expirationDate && basket.Status == BasketStatus.Active)
            {
                basket.Status = BasketStatus.Expired;
                basket.UpdatedAt = DateTimeOffset.UtcNow;
                await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
            }
        }

        // If basket doesn't exist or is expired, create new
        if (basket is null || basket.Status == BasketStatus.Expired)
        {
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
        else
        {
            var removedInvalidItems = BasketCleanup.RemoveInvalidItems(basket);
            var refreshedSnapshots = await RefreshIncompleteSnapshotsAsync(basket, cancellationToken).ConfigureAwait(false);

            var normalized = false;
            if (basket.Status == BasketStatus.Active && basket.DeliveryMethod is null)
            {
                basket.DeliveryMethod = DeliveryMethodType.PayInStore;
                normalized = true;
            }

            if (basket.Status == BasketStatus.Active && basket.PaymentMethod is null)
            {
                basket.PaymentMethod = PaymentMethod.PayInStore;
                normalized = true;
            }

            if (removedInvalidItems || normalized || refreshedSnapshots)
            {
                basket.UpdatedAt = DateTimeOffset.UtcNow;
                await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
            }
        }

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

    private async Task<bool> RefreshIncompleteSnapshotsAsync(Basket basket, CancellationToken cancellationToken)
    {
        var changed = false;
        foreach (var item in basket.Items.Where(NeedsSnapshotRefresh))
        {
            try
            {
                var product = await _catalogService.GetProductAsync(item.ItemId.ToString(), cancellationToken).ConfigureAwait(false);
                if (product is null)
                {
                    continue;
                }

                item.TitleSnapshot = product.Title;
                item.ImageUrlSnapshot = product.ImageUrl;
                item.ImageUrl = product.ImageUrl;
                item.ProductSnapshot = JsonSerializer.Serialize(product);
                if (product.Stock.HasValue && product.Stock.Value > 0)
                {
                    item.MaxQuantity = decimal.Floor(product.Stock.Value);
                }

                changed = true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to refresh basket snapshot metadata for basket {BasketId}, item {ItemId}",
                    basket.Id,
                    item.ItemId);
            }
        }

        return changed;
    }

    private static bool NeedsSnapshotRefresh(BasketItem item)
    {
        if (item.ItemId == Guid.Empty || item.Quantity <= 0)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(item.ProductSnapshot))
        {
            return true;
        }

        var title = item.TitleSnapshot?.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            return true;
        }

        return string.Equals(title, "کالا", StringComparison.OrdinalIgnoreCase);
    }
}
