using EventBus.Core;

namespace CatalogService.Contracts.Events;

public sealed record CatalogProductBecameAvailableIntegrationEvent : IntegrationEvent
{
    public override string SourceService => "CatalogService";

    public required string ProductTitle { get; init; }
    public required string ProductCode { get; init; }
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public string? ImageUrl { get; init; }
}
