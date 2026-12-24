namespace CatalogService.Application.Features.Prices.Dtos;

public sealed record ResolvedPriceDto(
    string SaleTypeId,
    string ItemId,
    string? UnitId,
    string? CurrencyId,
    decimal? Fee,
    bool Found);

