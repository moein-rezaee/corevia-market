namespace OrderService.Domain.Options;

/// <summary>
/// Customer-scoped, Consul-first gate for the durable Woo quotation-created event.
/// See docs/specs/woo-quotation-receipt-flow.md, Stage 5. Default off: writing
/// the event outbox row (now into a separate Corevia-owned database, not
/// Sepidar's) must stay opt-in per customer until the InvoiceService
/// consumer accepts the flow end to end.
/// </summary>
public sealed class WooQuotationEventOptions
{
	public const string SectionName = "WooQuotationEvent";

	public bool Enabled { get; set; }

	/// <summary>
	/// Kept at 30s (not the original 15s) so the background publisher's own
	/// bulk delete/update transaction runs half as often - see the "Outbox
	/// transaction footprint" concern in docs/specs/woo-quotation-receipt-flow.md.
	/// This now runs against the separate outbox database (Stage 5), not
	/// Sepidar, but the batching discipline is kept regardless.
	/// </summary>
	public int PollIntervalSeconds { get; set; } = 30;

	public int BatchSize { get; set; } = 20;

	/// <summary>
	/// How often the read-only reconciliation pass re-derives missed outbox
	/// rows directly from Sepidar (Stage 5's safety net for the fast path's
	/// best-effort write). This is the only remaining touchpoint with the
	/// customer's Sepidar database, and it is SELECT-only.
	/// </summary>
	public int ReconciliationIntervalSeconds { get; set; } = 120;

	/// <summary>
	/// A quotation younger than this is never reconciled yet, so the
	/// reconciliation pass does not race the fast path for a quotation it
	/// simply has not had time to process.
	/// </summary>
	public int ReconciliationGraceMinutes { get; set; } = 3;

	/// <summary>
	/// Bounds the reconciliation SELECT to recent quotations only, so the
	/// query stays cheap and does not scan the customer's full quotation
	/// history on every pass.
	/// </summary>
	public int ReconciliationLookbackHours { get; set; } = 24;

	/// <summary>
	/// The same structured marker key InvoiceService's
	/// QuotationReceiptFlowOptions.GatewayMarkerKey looks for in
	/// SLS.Quotation.Description (see WooQuotationReceiptHandler). Used here
	/// only as a read-only SQL filter to recognize which quotations are
	/// Woo-origin during reconciliation - not to resolve the gateway itself.
	/// </summary>
	public string GatewayMarkerKey { get; set; } = "GATEWAY";
}
