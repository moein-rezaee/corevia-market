using BasketService.Application.Common.Pagination;
using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Application.Features.Baskets.Mappers;
using BasketService.Domain.Ports;
using MediatR;

namespace BasketService.Application.Features.Baskets.Queries.GetPaged;

public sealed class GetBasketsPagedQueryHandler : IRequestHandler<GetBasketsPagedQuery, PagedResponse<BasketDto>>
{
    private readonly IBasketRepository _repository;

    public GetBasketsPagedQueryHandler(IBasketRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<BasketDto>> Handle(GetBasketsPagedQuery request, CancellationToken cancellationToken)
    {
        var (items, total) = await _repository.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken).ConfigureAwait(false);

        var dtos = items.Select(basket =>
        {
            var totalPrice = basket.Items.Sum(i => i.NetPrice ?? 0);
            var discountAmount = basket.Items.Sum(i => (i.UnitPrice ?? 0) * (i.DiscountPercent ?? 0) / 100 * i.Quantity);
            var taxAmountTotal = basket.Items.Sum(i => i.TaxAmount ?? 0);
            var shippingCost = basket.ShippingCost;
            var currency = basket.Currency;
            var isGuest = basket.IsGuest;

            var itemDtos = basket.Items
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
                itemDtos);
        }).ToArray();

        return new PagedResponse<BasketDto>(dtos, request.PageNumber, request.PageSize, total);
    }
}
