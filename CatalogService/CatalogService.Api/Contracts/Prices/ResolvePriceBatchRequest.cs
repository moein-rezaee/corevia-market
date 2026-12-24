using System.Collections.Generic;

namespace CatalogService.Api.Contracts.Prices;

public sealed class ResolvePriceBatchRequest
{
    public IReadOnlyCollection<ResolvePriceItemRequest> Items { get; init; } = Array.Empty<ResolvePriceItemRequest>();
}

public sealed class ResolvePriceItemRequest
{
    public string SaleTypeId { get; init; } = string.Empty;
    public string ItemId { get; init; } = string.Empty;
    public string? UnitId { get; init; }
}

