namespace CatalogService.Domain.Entities;

public sealed record SaleType
{
    public string Id { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public SaleTypeMarket Market { get; init; }
    public bool IsAvailable { get; init; }
}
