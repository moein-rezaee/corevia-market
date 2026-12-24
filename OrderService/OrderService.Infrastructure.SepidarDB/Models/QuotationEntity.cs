namespace OrderService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for SLS.Quotation table (Orders are stored as Quotations in Sepidar)
/// </summary>
internal sealed class QuotationEntity
{
	public int QuotationId { get; set; }
	public string? Guid { get; set; }
	public int Number { get; set; }
	public DateTime Date { get; set; }
	public DateTime ExpirationDate { get; set; }
	public bool Closed { get; set; }
	public int CurrencyRef { get; set; }
	public int CustomerPartyRef { get; set; }
	public string? CustomerRealName { get; set; }
	public int? PartyAddressRef { get; set; }
	public int SaleTypeRef { get; set; }
	public int DeliveryLocationRef { get; set; }
	public decimal Price { get; set; }
	public decimal PriceInBaseCurrency { get; set; }
	public decimal? Discount { get; set; }
	public decimal? DiscountInBaseCurrency { get; set; }
	public decimal? Tax { get; set; }
	public decimal? TaxInBaseCurrency { get; set; }
	public decimal? Duty { get; set; }
	public decimal? DutyInBaseCurrency { get; set; }
	public decimal? Addition { get; set; }
	public decimal? AdditionInBaseCurrency { get; set; }
	public decimal AdditionFactor_VatEffective { get; set; }
	public decimal AdditionFactorInBaseCurrency_VatEffective { get; set; }
	public decimal AdditionFactor_VatIneffective { get; set; }
	public decimal AdditionFactorInBaseCurrency_VatIneffective { get; set; }
	public decimal NetPriceInBaseCurrency { get; set; }
	public decimal Rate { get; set; } = 1;
	public int Version { get; set; } = 1;
	public int Creator { get; set; } = 1;
	public DateTime CreationDate { get; set; } = DateTime.Now;
	public int LastModifier { get; set; } = 1;
	public DateTime LastModificationDate { get; set; } = DateTime.Now;
	public int FiscalYearRef { get; set; }
	public int? ReceiptRef { get; set; }
	public int? PaymentRef { get; set; }

	/// <summary>
	/// Roadmap Feature 4 (pre-invoice description). Previously unmapped on
	/// this direct-SQL (SepidarDB) path - it was never read or written here,
	/// unlike the SepidarRest paths (SepidarOrderProvider,
	/// AsyncSepidarOrderRepository), which already send a Description via
	/// Sepidar's REST API. Assumed to exist as a column on the real
	/// SLS.Quotation table by analogy with that REST usage and with
	/// QuotationItemEntity's own mapped Description column; must be verified
	/// against a live Sepidar database before this reaches a SepidarDB
	/// customer.
	/// </summary>
	public string? Description { get; set; }

	// Navigation properties
	public ICollection<QuotationItemEntity> Items { get; set; } = new List<QuotationItemEntity>();
}
