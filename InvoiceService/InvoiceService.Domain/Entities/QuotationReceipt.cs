namespace InvoiceService.Domain.Entities;

/// <summary>
/// Input for creating a Sepidar receipt from a Woo-origin pre-invoice
/// (SLS.Quotation), deliberately separate from <see cref="Receipt"/>: it has
/// no InvoiceId field, so it is structurally impossible for this path to
/// fabricate an invoice reference. See docs/specs/woo-quotation-receipt-flow.md.
/// </summary>
public sealed class QuotationReceipt
{
	public string QuotationId { get; set; } = string.Empty;
	public string GatewayToken { get; set; } = string.Empty;
	/// <summary>WooCommerce gateway transaction identifier, copied to the Sepidar POS tracking code when present.</summary>
	public string? TransactionId { get; set; }
}
