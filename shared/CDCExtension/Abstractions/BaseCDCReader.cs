using CDCExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CDCExtension.Abstractions;

/// <summary>
/// Abstract base class for CDC reader implementations.
/// Provides virtual methods that can be overridden by specific implementations.
/// </summary>
public abstract class BaseCDCReader(
	    CDCEntityMappingRegistry registry,
	    IOptions<CDCOptions> options,
	    ILogger logger) : ICDCReader
{
	protected readonly CDCEntityMappingRegistry Registry = registry;
	protected readonly CDCOptions Options = options.Value;
	protected readonly ILogger Logger = logger;

	/// <summary>
	/// Check if CDC is properly configured and accessible.
	/// Override this method in derived classes for database-specific implementation.
	/// </summary>
	public virtual Task<bool> CheckCDCEnabledAsync(CancellationToken cancellationToken = default)
	{
		return Task.FromResult(Options.Enabled);
	}

	/// <summary>
	/// Ensure CDC is enabled on the database and all required tables.
	/// Override this method in derived classes for database-specific implementation.
	/// </summary>
	public virtual Task<CDCSetupResult> EnsureCDCEnabledAsync(
	    IEnumerable<string> enabledEntityTypes,
	    CancellationToken cancellationToken = default)
	{
		var entityTypesList = enabledEntityTypes.ToList();

		var result = new CDCSetupResult
		{
			Success = true,
			Message = $"CDC setup completed for {entityTypesList.Count} entity types",
			DatabaseCDCWasEnabled = true,
			DatabaseCDCEnabledNow = true,
			TablesAlreadyEnabled = entityTypesList,
			TablesEnabledNow = [],
			TablesFailed = [],
			Errors = []
		};

		Logger.LogInformation(
		    "CDC setup completed. EntityTypes: {EntityTypes}",
		    string.Join(", ", entityTypesList));

		return Task.FromResult(result);
	}

	/// <summary>
	/// Get pending changes for a specific entity type.
	/// Override this method in derived classes for database-specific implementation.
	/// </summary>
	public virtual Task<IReadOnlyCollection<Abstractions.CDCChange>> GetPendingChangesAsync(
	    string entityType,
	    int batchSize,
	    CancellationToken cancellationToken = default)
	{
		Logger.LogDebug("Getting pending changes for {EntityType}, batch size: {BatchSize}",
		    entityType, batchSize);

		return Task.FromResult((IReadOnlyCollection<Abstractions.CDCChange>)Array.Empty<Abstractions.CDCChange>());
	}

	/// <summary>
	/// Update tracking position after successfully processing changes.
	/// Override this method in derived classes to persist tracking state.
	/// </summary>
	public virtual Task UpdateTrackingPositionAsync(
	    string entityType,
	    byte[] lastLsn,
	    int processedCount,
	    CancellationToken cancellationToken = default)
	{
		Logger.LogDebug(
		    "Updated tracking position for {EntityType}: processed {Count}",
		    entityType, processedCount);

		return Task.CompletedTask;
	}

	/// <summary>
	/// Record an error during CDC processing.
	/// Override this method in derived classes to persist error information.
	/// </summary>
	public virtual Task RecordErrorAsync(
	    string entityType,
	    string errorMessage,
	    CancellationToken cancellationToken = default)
	{
		Logger.LogWarning("Recorded error for {EntityType}: {Error}", entityType, errorMessage);
		return Task.CompletedTask;
	}

	/// <summary>
	/// Get tracking status for all entity types.
	/// Override this method in derived classes to return database-specific status.
	/// </summary>
	public virtual Task<IReadOnlyCollection<CDCTrackingStatus>> GetTrackingStatusAsync(
	    CancellationToken cancellationToken = default)
	{
		var statuses = Registry.GetEntityTypes().Select(entityType => new CDCTrackingStatus
		{
			EntityType = entityType,
			CaptureInstance = GetCaptureInstanceName(entityType),
			IsEnabled = true,
			IsPaused = false,
			TotalProcessed = 0,
			LastProcessedTime = null,
			ConsecutiveErrors = 0,
			LastError = null,
			SyncStatus = "Initialized"
		}).ToList();

		return Task.FromResult((IReadOnlyCollection<CDCTrackingStatus>)statuses.AsReadOnly());
	}

	/// <summary>
	/// Resume CDC processing for a paused entity type.
	/// Override this method in derived classes to update database state.
	/// </summary>
	public virtual Task ResumeEntityTypeAsync(
	    string entityType,
	    CancellationToken cancellationToken = default)
	{
		Logger.LogInformation("Resumed CDC processing for {EntityType}", entityType);
		return Task.CompletedTask;
	}

	/// <summary>
	/// Pause CDC processing for an entity type.
	/// Override this method in derived classes to update database state.
	/// </summary>
	public virtual Task PauseEntityTypeAsync(
	    string entityType,
	    CancellationToken cancellationToken = default)
	{
		Logger.LogInformation("Paused CDC processing for {EntityType}", entityType);
		return Task.CompletedTask;
	}

	/// <summary>
	/// Get list of enabled entity types based on configuration.
	/// Services can override this to provide custom entity filtering logic.
	/// </summary>
	protected virtual List<string> GetEnabledEntityTypes()
	{
		return Registry.GetEntityTypes()
		    .Where(et => Options.EntityTypes.GetValueOrDefault(et, true))
		    .ToList();
	}

	/// <summary>
	/// Get the capture instance name for an entity type.
	/// </summary>
	protected virtual string GetCaptureInstanceName(string entityType)
	{
		var mapping = Registry.GetMapping(entityType);
		return mapping?.CaptureInstance ?? $"{entityType}_CDC";
	}
}
