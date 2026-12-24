namespace OrderService.Infrastructure.SepidarDB.Models;

/// <summary>Broker share linked to an SLS.Quotation row in Sepidar.</summary>
internal sealed class QuotationCommissionBrokerEntity
{
	public int QuotationCommissionBrokerId { get; set; }
	public int QuotationRef { get; set; }
	public int PartyRef { get; set; }
	public decimal SalePortionPercent { get; set; }
}
