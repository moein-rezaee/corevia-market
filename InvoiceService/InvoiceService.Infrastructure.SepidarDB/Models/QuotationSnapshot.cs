namespace InvoiceService.Infrastructure.SepidarDB.Models;

internal sealed class QuotationSnapshot
{
	public int QuotationId { get; set; }
	public int Number { get; set; }
	public DateTime Date { get; set; }
	public int CurrencyRef { get; set; }
	public int CustomerPartyRef { get; set; }
	public string? CustomerRealName { get; set; }
	public string? CustomerRealNameEn { get; set; }
	public int? PartyAddressRef { get; set; }
	public int SaleTypeRef { get; set; }
	public int DeliveryLocationRef { get; set; }
	public decimal Price { get; set; }
	public decimal PriceInBaseCurrency { get; set; }
	public decimal? Discount { get; set; }
	public decimal? DiscountInBaseCurrency { get; set; }
	public decimal? Addition { get; set; }
	public decimal? AdditionInBaseCurrency { get; set; }
	public decimal? Tax { get; set; }
	public decimal? TaxInBaseCurrency { get; set; }
	public decimal? Duty { get; set; }
	public decimal? DutyInBaseCurrency { get; set; }
	public decimal AdditionFactorVatEffective { get; set; }
	public decimal AdditionFactorInBaseCurrencyVatEffective { get; set; }
	public decimal AdditionFactorVatIneffective { get; set; }
	public decimal AdditionFactorInBaseCurrencyVatIneffective { get; set; }
	public decimal NetPriceInBaseCurrency { get; set; }
	public decimal Rate { get; set; }
	public int Version { get; set; }
	public int Creator { get; set; }
	public DateTime CreationDate { get; set; }
	public int LastModifier { get; set; }
	public DateTime LastModificationDate { get; set; }
	public int FiscalYearRef { get; set; }
}

internal sealed class QuotationItemSnapshot
{
	public int QuotationItemId { get; set; }
	public int QuotationRef { get; set; }
	public int RowId { get; set; }
	public int ItemRef { get; set; }
	public int? TracingRef { get; set; }
	public int? StockRef { get; set; }
	public decimal Quantity { get; set; }
	public decimal? SecondaryQuantity { get; set; }
	public decimal Fee { get; set; }
	public decimal Price { get; set; }
	public decimal PriceInBaseCurrency { get; set; }
	public decimal Discount { get; set; }
	public decimal DiscountInBaseCurrency { get; set; }
	public decimal PriceInfoDiscountRate { get; set; }
	public decimal PriceInfoPriceDiscount { get; set; }
	public decimal PriceInfoPercentDiscount { get; set; }
	public decimal CustomerDiscount { get; set; }
	public decimal CustomerDiscountRate { get; set; }
	public decimal AggregateAmountDiscountRate { get; set; }
	public decimal AggregateAmountPriceDiscount { get; set; }
	public decimal AggregateAmountPercentDiscount { get; set; }
	public decimal? Addition { get; set; }
	public decimal? AdditionInBaseCurrency { get; set; }
	public decimal? Tax { get; set; }
	public decimal? TaxInBaseCurrency { get; set; }
	public decimal? Duty { get; set; }
	public decimal? DutyInBaseCurrency { get; set; }
	public decimal AdditionFactorVatEffective { get; set; }
	public decimal AdditionFactorInBaseCurrencyVatEffective { get; set; }
	public decimal AdditionFactorVatIneffective { get; set; }
	public decimal AdditionFactorInBaseCurrencyVatIneffective { get; set; }
	public decimal NetPriceInBaseCurrency { get; set; }
	public decimal Rate { get; set; }
	public string? Description { get; set; }
}
