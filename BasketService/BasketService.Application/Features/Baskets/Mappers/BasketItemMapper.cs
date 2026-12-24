using BasketService.Application.Features.Baskets.Dtos;
using BasketService.Domain.Entities;

namespace BasketService.Application.Features.Baskets.Mappers;

public static class BasketItemMapper
{
    public static BasketItemDto ToDto(this BasketItem item)
    {
        return new BasketItemDto(
            item.Id,
            item.ItemId,
            item.SaleTypeId,
            item.UnitId,
            item.Quantity,
            item.UnitPrice,
            item.NetPrice,
            item.TitleSnapshot,
            item.ImageUrlSnapshot,
            item.ImageUrl,
            item.ProductSnapshot,
            item.DiscountPercent,
            item.TaxAmount,
            item.MaxQuantity);
    }
}
