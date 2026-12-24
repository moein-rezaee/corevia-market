using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Helpers;
using BasketService.Application.Features.Baskets.Mappers;
using BasketService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using MediatR;

namespace BasketService.Application.Features.Baskets.Commands.UpdateItem;

public sealed class UpdateBasketItemCommandHandler : IRequestHandler<UpdateBasketItemCommand, BasketDto>
{
    private readonly IBasketRepository _repository;

    public UpdateBasketItemCommandHandler(IBasketRepository repository)
    {
        _repository = repository;
    }

    public async Task<BasketDto> Handle(UpdateBasketItemCommand request, CancellationToken cancellationToken)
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

        var cleanedInvalidItems = BasketCleanup.RemoveInvalidItems(basket);
        var mergedDuplicateItems = BasketCleanup.MergeDuplicateItems(basket);
        if (cleanedInvalidItems || mergedDuplicateItems)
        {
            basket.UpdatedAt = DateTimeOffset.UtcNow;
            await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);
        }

        var item = basket.Items.FirstOrDefault(i => i.Id == request.ItemId);
        if (item is null)
            throw new NotFoundException("Basket item not found.", "basket_item_not_found");


        if (request.Quantity <= 0)
            basket.Items.Remove(item);
        else
        {
            if (item.MaxQuantity.HasValue && request.Quantity > item.MaxQuantity.Value)
                throw new BadRequestException($"Quantity exceeds allowed maximum for item {item.ItemId}", "MaxQuantityExceeded");
            item.Quantity = request.Quantity;
            item.NetPrice = item.UnitPrice.HasValue ? item.UnitPrice.Value * item.Quantity : null;
        }

        basket.UpdatedAt = DateTimeOffset.UtcNow;
        await _repository.UpdateAsync(basket, cancellationToken).ConfigureAwait(false);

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
}
