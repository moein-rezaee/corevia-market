namespace InvoiceService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for SLS.InvoiceItem table
/// </summary>
internal sealed class InvoiceItemEntity
{
	public int InvoiceItemId { get; set; }
	public string? Guid { get; set; }
	public int? InvoiceRef { get; set; }
	public int? RowId { get; set; }
	public int? ItemRef { get; set; }
	public string? ItemTitle { get; set; }
	public int? TracingRef { get; set; }
	public int? StockRef { get; set; }
	public double? Quantity { get; set; }
	public double? SecondaryQuantity { get; set; }
	public double? Fee { get; set; }
	public double? Price { get; set; }
	public double? Discount { get; set; }
	public double? Tax { get; set; }
	public double? Duty { get; set; }
	public double? Addition { get; set; }
	public double? NetPrice { get; set; }
	public double? PriceInBaseCurrency { get; set; }
	public double? DiscountInBaseCurrency { get; set; }
	public double? PriceInfoDiscountRate { get; set; }
	public double? PriceInfoPriceDiscount { get; set; }
	public double? PriceInfoPercentDiscount { get; set; }
	public double? CustomerDiscount { get; set; }
	public double? CustomerDiscountRate { get; set; }
	public double? AggregateAmountDiscountRate { get; set; }
	public double? AggregateAmountPriceDiscount { get; set; }
	public double? AggregateAmountPercentDiscount { get; set; }
	public double? AdditionInBaseCurrency { get; set; }
	public double? TaxInBaseCurrency { get; set; }
	public double? DutyInBaseCurrency { get; set; }
	public double AdditionFactorVatEffective { get; set; }
	public double AdditionFactorInBaseCurrencyVatEffective { get; set; }
	public double AdditionFactorVatIneffective { get; set; }
	public double AdditionFactorInBaseCurrencyVatIneffective { get; set; }
	public double NetPriceInBaseCurrency { get; set; }
	public double? Rate { get; set; }
	public int? QuotationItemRef { get; set; }
	public int? OrderItemRef { get; set; }
	public string? Description { get; set; }
	public string? DescriptionEn { get; set; }
	public bool IsAggregateDiscountInvoiceItem { get; set; }
	public double? ProductPackQuantity { get; set; }
	public int? DiscountInvoiceItemRef { get; set; }
	public int? ProductPackRef { get; set; }
	public int? DiscountItemGroupRef { get; set; }
	public double? BankFeeForCurrencySale { get; set; }
	public double? BankFeeForCurrencySaleInBaseCurrency { get; set; }
	public double TaxPayerCurrencyPurchaseRate { get; set; }

	// Navigation property
	public InvoiceEntity? Invoice { get; set; }
}
