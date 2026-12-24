namespace InvoiceService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for SLS.Invoice table
/// </summary>
internal sealed class InvoiceEntity
{
	public int InvoiceId { get; set; }
	public string? Guid { get; set; }
	public int? Number { get; set; }
	public string? Description { get; set; }
	public DateTime? Date { get; set; }
	public int? QuotationRef { get; set; }
	public int? OrderRef { get; set; }
	public int? CustomerRef { get; set; }
	public string? CustomerRealName { get; set; }
	public string? CustomerRealNameEn { get; set; }
	public int? CurrencyRef { get; set; }
	public int? SLRef { get; set; }
	public int? DeliveryLocationRef { get; set; }
	public double? Rate { get; set; }
	public int? SaleTypeRef { get; set; }
	public int? AddressRef { get; set; }
	public double? Price { get; set; }
	public double? Tax { get; set; }
	public double? Duty { get; set; }
	public double? Discount { get; set; }
	public double? Addition { get; set; }
	public double? NetPrice { get; set; }
	public int? StateRef { get; set; }
	public double? PriceInBaseCurrency { get; set; }
	public double? DiscountInBaseCurrency { get; set; }
	public double? AdditionInBaseCurrency { get; set; }
	public double? TaxInBaseCurrency { get; set; }
	public double? DutyInBaseCurrency { get; set; }
	public double AdditionFactorVatEffective { get; set; }
	public double AdditionFactorInBaseCurrencyVatEffective { get; set; }
	public double AdditionFactorVatIneffective { get; set; }
	public double AdditionFactorInBaseCurrencyVatIneffective { get; set; }
	public double NetPriceInBaseCurrency { get; set; }
	public int? Version { get; set; }
	public int? Creator { get; set; }
	public DateTime? CreationDate { get; set; }
	public int? LastModifier { get; set; }
	public DateTime? LastModificationDate { get; set; }
	public int? FiscalYearRef { get; set; }
	public int? VoucherRef { get; set; }
	public int? AgreementRef { get; set; }
	public bool ShouldControlCustomerCredit { get; set; }
	public int SettlementType { get; set; }
	public DateTime? TaxPayerBillIssueDateTime { get; set; }
	public bool? BaseOnInventoryDelivery { get; set; }

	// Navigation properties
	public ICollection<InvoiceItemEntity> Items { get; set; } = new List<InvoiceItemEntity>();
}
