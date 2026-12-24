using EventBus.Core;

namespace CatalogService.Contracts.Events;

/// <summary>
/// Signals that a product's syncable fields (price, stock, active/sellable status,
/// title) changed and downstream consumers should re-read the current state from
/// the Product API rather than trust any payload carried here — this event is a
/// notification, not a snapshot, so it stays valid even if the consumer processes
/// it after further changes have happened. It is published for each current Item
/// row observed by SQL Change Tracking; deletes have no current row and are not published.
/// </summary>
public sealed record CatalogProductChangedIntegrationEvent : IntegrationEvent
{
    public override string SourceService => "CatalogService";

    public required string ProductCode { get; init; }
}
