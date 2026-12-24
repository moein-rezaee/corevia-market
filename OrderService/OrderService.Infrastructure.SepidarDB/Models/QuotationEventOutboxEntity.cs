namespace OrderService.Infrastructure.SepidarDB.Models;

/// <summary>
/// Corevia-owned durable outbox row for the Woo quotation-created event.
/// Lives in its own separate database (QuotationEventOutboxDbContext), NOT
/// in Sepidar's - see docs/specs/woo-quotation-receipt-flow.md, Stage 5: no
/// write transaction of any size or frequency against the customer's live
/// Sepidar SQL Server is acceptable for this mechanism, per field evidence
/// that even a minimal batched footprint there measurably slowed a
/// customer's Sepidar software. A fast path writes this row right after the
/// quotation transaction commits (best-effort, non-fatal on failure); a
/// separate read-only reconciliation pass against Sepidar backfills any row
/// the fast path missed (see WooQuotationOutboxReconciliationHostedService).
/// QuotationRef is the primary key, guaranteeing exactly one outbox row per
/// quotation and giving the fast path and the reconciliation pass a safe,
/// constraint-based way to race for the same quotation without duplicating
/// it. EventId is the quotation's own persisted Guid, so retries and
/// redeliveries never mint a second logical event for the same quotation. A
/// background publisher polls the rows whose PublishedAt is still null and
/// stamps PublishedAt on every row it just published successfully with a
/// single statement (see QuotationEventOutboxPublisherHostedService). A
/// published row is kept until it is older than the reconciliation lookback
/// window plus a margin, then purged: deleting it right after publishing made
/// the reconciliation pass see it as "missed" and re-insert and re-publish
/// every Woo quotation of the last lookback window on every pass, forever.
/// </summary>
internal sealed class QuotationEventOutboxEntity
{
	public int QuotationRef { get; set; }
	public Guid EventId { get; set; }
	public int? OrderNumber { get; set; }
	public string? CustomerBusinessId { get; set; }
	public string? Description { get; set; }
	public decimal TotalAmount { get; set; }
	public DateTime QuotationDate { get; set; }
	public DateTime CreatedAt { get; set; }
	public int Attempts { get; set; }
	public DateTime? PublishedAt { get; set; }
}
