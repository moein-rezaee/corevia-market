using EventBus.Core;

namespace InvoiceService.Contracts.Events;

public sealed record PaymentNoticeApprovedIntegrationEvent : IntegrationEvent
{
    public override string SourceService => "InvoiceService";

    public required string ReceiptId { get; init; }
    public string? InvoiceId { get; init; }
    public int? Number { get; init; }
    public DateTime? Date { get; init; }
    public int ApprovedStatusCode { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal ReceiptAmount { get; init; }
    public string? Description { get; init; }
}
