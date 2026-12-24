namespace CatalogService.Application.Features.Stocks.Dtos;

public sealed record StockAvailabilityDto(
    string ItemId,
    string? UnitId,
    decimal Quantity,
    bool Available,
    decimal? AvailableQuantity);

