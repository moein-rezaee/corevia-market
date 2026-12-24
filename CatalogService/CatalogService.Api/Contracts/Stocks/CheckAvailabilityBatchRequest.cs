using System.Collections.Generic;

namespace CatalogService.Api.Contracts.Stocks;

public sealed class CheckAvailabilityBatchRequest
{
    public IReadOnlyCollection<CheckAvailabilityItemRequest> Items { get; init; } = Array.Empty<CheckAvailabilityItemRequest>();
}

public sealed class CheckAvailabilityItemRequest
{
    public string ItemId { get; init; } = string.Empty;
    public string? UnitId { get; init; }
    public decimal Quantity { get; init; }
}

