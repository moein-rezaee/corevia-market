using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Helpers;
using BasketService.Application.Features.Baskets.Mappers;
using BasketService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BasketService.Application.Features.Baskets.Commands.RemoveItem;

public sealed class RemoveBasketItemCommandHandler : IRequestHandler<RemoveBasketItemCommand, BasketDto>
{
    private readonly IBasketRepository _repository;
    private readonly ILogger<RemoveBasketItemCommandHandler> _logger;

    public RemoveBasketItemCommandHandler(
        IBasketRepository repository,
        ILogger<RemoveBasketItemCommandHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<BasketDto> Handle(RemoveBasketItemCommand request, CancellationToken cancellationToken)
    {
        var basket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false);
        if (basket is null)
        {
            throw new NotFoundException("Basket not found.", "basket_not_found");
        }

        await BasketCheckoutLockRecovery.EnsureNotLockedAsync(
            _repository,
            basket,
            "BasketMutationInProgress",
            "یک عملیات دیگر روی سبد خرید در حال انجام است. لطفاً چند لحظه بعد دوباره تلاش کنید.",
            cancellationToken).ConfigureAwait(false);

        var item = basket.Items.FirstOrDefault(i => i.Id == request.ItemId);
        // Delete must be idempotent: if item is already removed, return current basket snapshot.
        if (item is not null)
        {
            var updatedAt = DateTimeOffset.UtcNow;
            try
            {
                var removed = await _repository
                    .RemoveItemAsync(basket.Id, request.ItemId, updatedAt, cancellationToken)
                    .ConfigureAwait(false);

                if (removed)
                {
                    basket.UpdatedAt = updatedAt;
                }

                basket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
                    ?? throw new ConflictException(
                        "Basket state could not be synchronized. Please refresh and try again.",
                        "BasketPersistenceConflict");
            }
            catch (Exception ex) when (IsRecoverablePersistenceConflict(ex))
            {
                _logger.LogWarning(ex,
                    "Recoverable basket delete persistence conflict for user {UserId}, item {ItemId}. Verifying persisted state.",
                    request.UserId,
                    request.ItemId);

                var latestBasket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false);
                if (latestBasket is null)
                {
                    throw new ConflictException(
                        "Basket state could not be synchronized. Please refresh and try again.",
                        "BasketPersistenceConflict");
                }

                basket = latestBasket;
            }
        }

        var totalPrice = basket.Items.Sum(i => i.NetPrice ?? 0);
        var discountAmount = basket.Items.Sum(i => (i.UnitPrice ?? 0) * (i.DiscountPercent ?? 0) / 100 * i.Quantity);
        var taxAmountTotal = basket.Items.Sum(i => i.TaxAmount ?? 0);
        var items = basket.Items.Select(i => i.ToDto()).ToArray();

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
            basket.ShippingCost,
            basket.Currency,
            basket.IsGuest,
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
}
