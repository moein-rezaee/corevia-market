using EventBus.Core;

namespace WooIntegrationEvents;

/// <summary>
/// Dedicated, durably-published event for a committed Woo-origin SLS.Quotation.
/// Published only by OrderService's QuotationEventOutboxPublisherHostedService,
/// after the quotation transaction has committed, using the quotation's own
/// persisted Guid as <see cref="EventId"/> so retries and redeliveries never
/// mint a second logical event for the same quotation. Consumed by
/// InvoiceService's WooQuotationReceiptHandler. This type is a small,
/// dependency-light shared contract (not a reference from one service's
/// assembly to the other's) so both sides can (de)serialize it without
/// coupling OrderService and InvoiceService together. See
/// docs/specs/woo-quotation-receipt-flow.md.
/// </summary>
public sealed record WooQuotationCreated : IntegrationEvent
{
	public override string SourceService => "OrderService";

	public required string QuotationBusinessId { get; init; }
	public int? OrderNumber { get; init; }
	public string? CustomerId { get; init; }
	public decimal TotalAmount { get; init; }
	public DateTime QuotationDate { get; init; }

	/// <summary>
	/// The quotation's own SLS.Quotation.Description, verbatim - the same
	/// structured-marker text Feature 4's PreInvoiceDescriptionTemplateRenderer
	/// writes (e.g. containing "GATEWAY:zarinpal"). Carried here so the
	/// InvoiceService consumer can resolve the payment gateway without a second
	/// database round trip; consumers must parse it as a structured KEY:value
	/// marker, never loose free text.
	/// </summary>
	public string? Description { get; init; }
}
