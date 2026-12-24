namespace CDCExtension.Abstractions;

/// <summary>
/// CDC status response containing configuration and tracking information.
/// </summary>
public sealed class CDCStatusResponse
{
	public bool Enabled { get; set; }
	public int PollingIntervalMs { get; set; }
	public int BatchSize { get; set; }
	public bool DatabaseCDCEnabled { get; set; }
	public List<EntityTrackingStatus> TrackingStatus { get; set; } = [];
}

/// <summary>
/// Per-entity tracking status.
/// </summary>
public sealed class EntityTrackingStatus
{
	public string EntityType { get; set; } = "";
	public string CaptureInstance { get; set; } = "";
	public bool IsEnabled { get; set; }
	public bool IsPaused { get; set; }
	public long TotalProcessed { get; set; }
	public DateTime? LastProcessedTime { get; set; }
	public int ConsecutiveErrors { get; set; }
	public string? LastError { get; set; }
	public string SyncStatus { get; set; } = "";
}

/// <summary>
/// CDC setup response.
/// </summary>
public sealed class CDCSetupResponse
{
	public bool Success { get; set; }
	public string Message { get; set; } = "";
	public bool DatabaseCDCWasEnabled { get; set; }
	public bool DatabaseCDCEnabledNow { get; set; }
	public List<string> TablesAlreadyEnabled { get; set; } = [];
	public List<string> TablesEnabledNow { get; set; } = [];
	public List<string> TablesFailed { get; set; } = [];
	public List<string> Errors { get; set; } = [];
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
