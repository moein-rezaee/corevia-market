namespace OrderService.Domain.Options;

/// <summary>
/// Customer-scoped mapping for the broker/share row written with a Woo-origin
/// Sepidar quotation. Disabled by default so unrelated order flows are unchanged.
/// </summary>
public sealed class QuotationCommissionBrokerOptions
{
	public const string SectionName = "QuotationCommissionBroker";

	public bool Enabled { get; set; }

	/// <summary>The Sepidar detailed-account code linked to the broker party.</summary>
	public string? BrokerPartyCode { get; set; }

	public decimal SalePortionPercent { get; set; } = 100m;

	/// <summary>
	/// True (default): the broker row is written only on a quotation whose description carries the
	/// structured Woo gateway marker, so other order flows are untouched. False: every quotation created
	/// through this service gets the broker row, independent of the description, the receipt flow and the
	/// payment gateway (a customer whose orders all come from the web shop, e.g. ItPaj).
	/// </summary>
	public bool RequireWooGatewayMarker { get; set; } = true;
}
