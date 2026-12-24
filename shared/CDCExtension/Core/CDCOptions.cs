namespace CDCExtension.Core;

/// <summary>
/// Configuration options for CDC (Change Data Capture) based synchronization.
/// </summary>
public class CDCOptions
{
	public const string SectionName = "CDC";

	/// <summary>
	/// SQL change source. Use ChangeTracking for SQL Server Express, which does
	/// not support native Change Data Capture.
	/// </summary>
	public string Provider { get; set; } = "SqlServerCdc";

	/// <summary>
	/// Enable CDC-based synchronization.
	/// When false, no CDC polling will occur.
	/// </summary>
	public bool Enabled { get; set; } = false;

	/// <summary>
	/// Polling interval in milliseconds for checking CDC tables.
	/// Lower values = more real-time but higher DB load.
	/// Default: 5000ms (5 seconds)
	/// </summary>
	public int PollingIntervalMs { get; set; } = 5000;

	/// <summary>
	/// Maximum number of changes to process per polling cycle.
	/// Default: 100
	/// </summary>
	public int BatchSize { get; set; } = 100;

	/// <summary>
	/// Sync existing data when service starts (before CDC polling).
	/// Useful for initial setup or after long downtime.
	/// Default: false
	/// </summary>
	public bool RunInitialSync { get; set; } = false;

	/// <summary>
	/// Automatically enable CDC on the database and tables if not already enabled.
	/// Repairs invalid dbo ownership before database CDC enablement when permitted.
	/// Requires sufficient SQL Server permissions for database ownership repair and CDC setup.
	/// Default: false
	/// </summary>
	public bool AutoEnableCDC { get; set; } = false;

	/// <summary>
	/// Enable detailed logging of CDC operations.
	/// Default: false
	/// </summary>
	public bool EnableDetailedLogging { get; set; } = false;

	/// <summary>
	/// Maximum consecutive errors before pausing CDC for a table.
	/// Default: 10
	/// </summary>
	public int MaxConsecutiveErrors { get; set; } = 10;

	/// <summary>
	/// Delay in milliseconds between processing batches.
	/// Default: 500ms
	/// </summary>
	public int BatchDelayMs { get; set; } = 500;

	/// <summary>
	/// Entity types to monitor. Key = entity type name, Value = enabled.
	/// If an entity type is not in this dictionary, it defaults to enabled.
	/// </summary>
	public Dictionary<string, bool> EntityTypes { get; set; } = new();

	/// <summary>
	/// Configuration for which tables to enable CDC on.
	/// </summary>
	public TableConfiguration Tables { get; set; } = new();
}

/// <summary>
/// Configuration for CDC tables.
/// </summary>
public class TableConfiguration
{
	public bool Items { get; set; } = true;
	public bool PriceNoteItems { get; set; } = true;
	public bool Stocks { get; set; } = true;
	public bool Units { get; set; } = true;
	public bool Currencies { get; set; } = true;
	public bool SaleTypes { get; set; } = true;
	public bool Party { get; set; } = true;
	public bool PartyAddress { get; set; } = true;
	public bool PartyPhone { get; set; } = true;
	public bool Grouping { get; set; } = true;
	public bool Quotation { get; set; } = true;
	public bool Invoice { get; set; } = true;
	public bool Receipt { get; set; } = true;
}
