namespace CustomerService.Infrastructure.SepidarDB;

public sealed class SepidarDbOptions
{
	public string ConnectionString { get; set; } = string.Empty;
	public string ProviderName { get; set; } = "sepidar";
	public int CommandTimeoutSeconds { get; set; } = 30;

	/// <summary>
	/// Optional customer-specific Sepidar customer grouping (GNR.Grouping.GroupingID) applied to
	/// every customer created without an explicit category. Null keeps the previous behavior.
	/// </summary>
	public int? DefaultCustomerGroupingRef { get; set; }

	/// <summary>
	/// Inclusive range the next customer detailed-account (ACC.DL, Type 2) code is taken from: the highest
	/// code inside the range plus one. Both null keeps the legacy 50000..89999 range. A customer whose
	/// accountants number customers from another range (ItPaj: 200000..299999) sets both.
	/// </summary>
	public int? CustomerDlCodeMin { get; set; }
	public int? CustomerDlCodeMax { get; set; }
	public SepidarDbDivisionTypeOptions DivisionTypes { get; set; } = new();
	public SepidarDbCounterSyncOptions CounterSync { get; set; } = new();
}

public sealed class SepidarDbDivisionTypeOptions
{
	public string Country { get; set; } = "Country";
	public string Province { get; set; } = "Province";
	public string City { get; set; } = "City";
}
