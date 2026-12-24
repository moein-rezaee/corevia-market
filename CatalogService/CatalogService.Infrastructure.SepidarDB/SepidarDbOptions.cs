namespace CatalogService.Infrastructure.SepidarDB;

public sealed class SepidarDbOptions
{
	public string ConnectionString { get; set; } = string.Empty;
	public string ProviderName { get; set; } = "sepidar";
	public int CommandTimeoutSeconds { get; set; } = 30;

	/// <summary>
	/// Customer-scoped override for where item stock/quantity is read from. Null/empty
	/// (the default) keeps today's behavior unchanged - quantity computed from
	/// FMK.ItemStockSummary/INV receipt+delivery ledgers. When set, it names a column
	/// on StockSourceTable (a Sepidar generic/user-defined field, e.g. "PropertyAmount7")
	/// that already holds this customer's authoritative available quantity. A missing,
	/// blank, or non-numeric source value is reported as unavailable to downstream sync
	/// and is never treated as an authoritative zero.
	/// </summary>
	public string? StockSourceField { get; set; }

	/// <summary>
	/// Table containing <see cref="StockSourceField"/>. Defaults to the historical
	/// FMK.Item source to preserve existing customer configuration.
	/// </summary>
	public string StockSourceTable { get; set; } = "FMK.Item";

	/// <summary>
	/// Item id/key column in <see cref="StockSourceTable"/>. Defaults to ItemId
	/// for the historical FMK.Item source.
	/// </summary>
	public string StockSourceItemIdColumn { get; set; } = "ItemId";
}
