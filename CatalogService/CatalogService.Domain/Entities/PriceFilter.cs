namespace CatalogService.Domain.Entities;

public sealed record PriceFilter(
    string? SaleTypeId,
    string? ItemId);
