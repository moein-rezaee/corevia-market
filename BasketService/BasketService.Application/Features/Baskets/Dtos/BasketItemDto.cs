namespace BasketService.Application.Features.Baskets.Dtos;

public sealed record BasketItemDto(
    Guid Id,
    Guid ItemId,
    Guid? SaleTypeId,
    Guid? UnitId,
    decimal Quantity,
    decimal? UnitPrice,
    decimal? NetPrice,
    string? TitleSnapshot,
    string? ImageUrlSnapshot,
    string? ImageUrl,
    string? ProductSnapshot,
    decimal? DiscountPercent,
    decimal? TaxAmount,
    decimal? MaxQuantity);
