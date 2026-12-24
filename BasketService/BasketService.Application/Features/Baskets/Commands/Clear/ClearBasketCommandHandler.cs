using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Helpers;
using BasketService.Application.Features.Baskets.Mappers;
using BasketService.Domain.Entities;
using BasketService.Domain.Enums;
using BasketService.Domain.Ports;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.Clear;

public sealed class ClearBasketCommandHandler : IRequestHandler<ClearBasketCommand, BasketDto>
{
    private readonly IBasketRepository _repository;

    public ClearBasketCommandHandler(IBasketRepository repository)
    {
        _repository = repository;
    }

    public async Task<BasketDto> Handle(ClearBasketCommand request, CancellationToken cancellationToken)
    {
        var basket = await _repository.GetByUserIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
                     ?? new Basket
                     {
                         Id = Guid.NewGuid(),
                         UserId = request.UserId,
                         Status = BasketStatus.Active,
                         DeliveryMethod = DeliveryMethodType.PayInStore,
                         PaymentMethod = PaymentMethod.PayInStore,
                         CreatedAt = DateTimeOffset.UtcNow,
                         UpdatedAt = DateTimeOffset.UtcNow
                     };

        await BasketCheckoutLockRecovery.EnsureNotLockedAsync(
            _repository,
            basket,
            "BasketMutationInProgress",
            "یک عملیات دیگر روی سبد خرید در حال انجام است. لطفاً چند لحظه بعد دوباره تلاش کنید.",
            cancellationToken).ConfigureAwait(false);

        basket.Items.Clear();
        basket.CouponCode = null;
        basket.AddressId = null;
        basket.DeliveryMethod = DeliveryMethodType.PayInStore;
        basket.PaymentMethod = PaymentMethod.PayInStore;
        basket.Status = BasketStatus.Active;
        basket.UpdatedAt = DateTimeOffset.UtcNow;

        if (basket.CreatedAt == default)
        {
            basket.CreatedAt = basket.UpdatedAt;
            basket = await _repository.AddAsync(basket, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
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
}
