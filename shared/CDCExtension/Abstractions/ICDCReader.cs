namespace CDCExtension.Abstractions;

/// <summary>
/// Port for reading changes from CDC (Change Data Capture) tables.
/// </summary>
public interface ICDCReader
{
	/// <summary>
	/// Check if CDC is properly configured and accessible.
	/// </summary>
	Task<bool> CheckCDCEnabledAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Ensure CDC is enabled on the database and all required tables.
	/// </summary>
	/// <param name="enabledEntityTypes">List of entity types that should have CDC enabled.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>Result indicating success/failure and any errors.</returns>
	Task<CDCSetupResult> EnsureCDCEnabledAsync(
	    IEnumerable<string> enabledEntityTypes,
	    CancellationToken cancellationToken = default);

	/// <summary>
	/// Get pending changes for a specific entity type.
	/// </summary>
	/// <param name="entityType">Type of entity (e.g., "Item", "Party", "Quotation").</param>
	/// <param name="batchSize">Maximum number of changes to return.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>List of CDC changes.</returns>
	Task<IReadOnlyCollection<CDCChange>> GetPendingChangesAsync(
	    string entityType,
	    int batchSize,
	    CancellationToken cancellationToken = default);

	/// <summary>
	/// Update tracking position after successfully processing changes.
	/// </summary>
	/// <param name="entityType">Type of entity.</param>
	/// <param name="lastLsn">Last processed LSN.</param>
	/// <param name="processedCount">Number of records processed.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	Task UpdateTrackingPositionAsync(
	    string entityType,
	    byte[] lastLsn,
	    int processedCount,
	    CancellationToken cancellationToken = default);

	/// <summary>
	/// Record an error during CDC processing.
	/// </summary>
	/// <param name="entityType">Type of entity.</param>
	/// <param name="errorMessage">Error message.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	Task RecordErrorAsync(
	    string entityType,
	    string errorMessage,
	    CancellationToken cancellationToken = default);

	/// <summary>
	/// Get tracking status for all entity types.
	/// </summary>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>Collection of tracking status for each entity type.</returns>
	Task<IReadOnlyCollection<CDCTrackingStatus>> GetTrackingStatusAsync(
	    CancellationToken cancellationToken = default);

	/// <summary>
	/// Resume CDC processing for a paused entity type.
	/// </summary>
	/// <param name="entityType">Type of entity.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	Task ResumeEntityTypeAsync(
	    string entityType,
	    CancellationToken cancellationToken = default);

	/// <summary>
	/// Pause CDC processing for an entity type.
	/// </summary>
	/// <param name="entityType">Type of entity.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	Task PauseEntityTypeAsync(
	    string entityType,
	    CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of CDC setup operation.
/// </summary>
public sealed record CDCSetupResult
{
	public bool Success { get; init; }
	public string Message { get; init; } = string.Empty;
	public bool DatabaseCDCWasEnabled { get; init; }
	public bool DatabaseCDCEnabledNow { get; init; }
	public List<string> TablesAlreadyEnabled { get; init; } = [];
	public List<string> TablesEnabledNow { get; init; } = [];
	public List<string> TablesFailed { get; init; } = [];
	public List<string> Errors { get; init; } = [];
}
/// <summary>
/// CDC tracking status for an entity type.
/// </summary>
public sealed class CDCTrackingStatus
{
	public string EntityType { get; set; } = string.Empty;
	public string CaptureInstance { get; set; } = string.Empty;
	public bool IsEnabled { get; set; }
	public bool IsPaused { get; set; }
	public long TotalProcessed { get; set; }
	public DateTime? LastProcessedTime { get; set; }
	public int ConsecutiveErrors { get; set; }
	public string? LastError { get; set; }
	public string SyncStatus { get; set; } = string.Empty;
}