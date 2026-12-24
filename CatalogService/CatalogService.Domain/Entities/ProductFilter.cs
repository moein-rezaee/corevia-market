namespace CatalogService.Domain.Entities;

public sealed record ProductFilter(
    string? Title,
    string? Category,
    string? Code,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool IncludeInactive,
    string? StockId,
    bool ApplyCurrentFiscalYear = false,
    IReadOnlyCollection<Guid>? SaleTypeIds = null);
