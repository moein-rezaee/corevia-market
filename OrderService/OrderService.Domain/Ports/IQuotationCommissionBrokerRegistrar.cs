namespace OrderService.Domain.Ports;

/// <summary>
/// Applies the customer-configured intermediary share to a Woo-origin
/// quotation when the active order provider supports direct SepidarDB writes.
/// </summary>
public interface IQuotationCommissionBrokerRegistrar
{
	/// <summary>
	/// Registers the configured broker for the quotation, if enabled and the
	/// persisted description carries the Woo gateway marker. When called from
	/// quotation creation, the registration participates in that transaction.
	/// </summary>
	Task<bool> RegisterConfiguredBrokerAsync(int quotationRef, CancellationToken cancellationToken);
}
