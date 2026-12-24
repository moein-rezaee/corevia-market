using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Mappers;
using BasketService.Domain.Ports;
using MediatR;

namespace BasketService.Application.Features.Baskets.Queries.GetById;

public sealed class GetBasketByIdQueryHandler : IRequestHandler<GetBasketByIdQuery, BasketDto?>
{
    private readonly IBasketRepository _repository;

    public GetBasketByIdQueryHandler(IBasketRepository repository)
    {
        _repository = repository;
    }

    public async Task<BasketDto?> Handle(GetBasketByIdQuery request, CancellationToken cancellationToken)
    {
        var basket = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (basket is null)
        {
            return null;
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
