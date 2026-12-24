using EventBus.Core;

namespace InvoiceService.Contracts.Events;

public sealed record InvoiceApprovedIntegrationEvent : IntegrationEvent
{
    public override string SourceService => "InvoiceService";

    public required string InvoiceId { get; init; }
    public int? Number { get; init; }
    public string? Description { get; init; }
    public DateTime? Date { get; init; }
    public string? CustomerId { get; init; }
    public string? OrderId { get; init; }
    public int PreviousStatusCode { get; init; }
    public int ApprovedStatusCode { get; init; }
    public decimal NetPrice { get; init; }
}
