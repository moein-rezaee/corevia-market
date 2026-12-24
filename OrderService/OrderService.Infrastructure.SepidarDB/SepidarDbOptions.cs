namespace OrderService.Infrastructure.SepidarDB;

public sealed class SepidarDbOptions
{
	public string ConnectionString { get; set; } = string.Empty;
	public string ProviderName { get; set; } = "sepidar";
	public int CommandTimeoutSeconds { get; set; } = 30;
	public SepidarDbCounterSyncOptions CounterSync { get; set; } = new();

	// Default references for creating new quotations
	public int DefaultCurrencyRef { get; set; } = 1;
	public int DefaultCustomerPartyRef { get; set; } = 1;
	public int DefaultSaleTypeRef { get; set; } = 1;

	/// <summary>
	/// Optional customer-specific Sepidar SaleType business ID for quotation headers.
	/// When configured, it takes precedence over the SaleTypeId sent with an order.
	/// </summary>
	public string? QuotationSaleTypeId { get; set; }

	/// <summary>
	/// Days until a newly created quotation expires (SLS.Quotation.ExpirationDate). Customer-specific;
	/// the default keeps the historical 30 days.
	/// </summary>
	public int QuotationExpirationDays { get; set; } = 30;

	public int DefaultDeliveryLocationRef { get; set; } = 1;
	public int DefaultFiscalYearRef { get; set; } = 1;
	public int DefaultItemRef { get; set; } = 1;

	/// <summary>
	/// False (default, unchanged): the pre-invoice description is written on the first quotation line.
	/// True: it is written as the "توضیحات" of the pre-invoice's "اطلاعات تکمیلی" tab (an FMK.ExtraData row,
	/// the same place a pre-invoice typed in Sepidar keeps it) and nothing is written on the lines.
	/// </summary>
	public bool QuotationNoteInExtraData { get; set; }
}
