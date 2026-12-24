using CDCExtension.Abstractions;
using CDCExtension.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CDCExtension.Services;

/// <summary>
/// Default implementation of CDC reader that uses in-memory state tracking.
/// Can be overridden by specific database implementations (SQL Server, PostgreSQL, etc).
/// </summary>
public class DefaultCDCReader : BaseCDCReader
{
	private readonly Dictionary<string, EntityTrackingState> _trackingState = new();
	private readonly Lock _stateLock = new();

	public DefaultCDCReader(
	    CDCEntityMappingRegistry registry,
	    IOptions<CDCOptions> options,
	    ILogger<DefaultCDCReader> logger)
	    : base(registry, options, logger as ILogger)
	{
		InitializeTrackingState();
	}

	private void InitializeTrackingState()
	{
		lock (_stateLock)
		{
			foreach (var entityType in Registry.GetEntityTypes())
			{
				if (!_trackingState.ContainsKey(entityType))
				{
					_trackingState[entityType] = new EntityTrackingState
					{
						EntityType = entityType,
						IsEnabled = true,
						IsPaused = false,
						TotalProcessed = 0,
						LastProcessedTime = null,
						ConsecutiveErrors = 0,
						LastError = null,
						SyncStatus = "Initialized"
					};
				}
			}
		}
	}

	/// <summary>
	/// Override to update tracking position in memory.
	/// </summary>
	public override Task UpdateTrackingPositionAsync(
	    string entityType,
	    byte[] lastLsn,
	    int processedCount,
	    CancellationToken cancellationToken = default)
	{
		lock (_stateLock)
		{
			if (_trackingState.TryGetValue(entityType, out var state))
			{
				state.TotalProcessed += processedCount;
				state.LastProcessedTime = DateTime.UtcNow;
				state.ConsecutiveErrors = 0;
				state.SyncStatus = "Synced";

				Logger.LogDebug(
				    "Updated tracking position for {EntityType}: processed {Count}, total {Total}",
				    entityType, processedCount, state.TotalProcessed);
			}
		}

		return Task.CompletedTask;
	}

	/// <summary>
	/// Override to record error in memory.
	/// </summary>
	public override Task RecordErrorAsync(
	    string entityType,
	    string errorMessage,
	    CancellationToken cancellationToken = default)
	{
		lock (_stateLock)
		{
			if (_trackingState.TryGetValue(entityType, out var state))
			{
				state.ConsecutiveErrors++;
				state.LastError = errorMessage;
				state.SyncStatus = "Error";

				Logger.LogWarning(
				    "Recorded error for {EntityType} (error count: {Count}): {Error}",
				    entityType, state.ConsecutiveErrors, errorMessage);
			}
		}

		return Task.CompletedTask;
	}

	/// <summary>
	/// Override to return in-memory tracking status.
	/// </summary>
	public override Task<IReadOnlyCollection<CDCTrackingStatus>> GetTrackingStatusAsync(
	    CancellationToken cancellationToken = default)
	{
		lock (_stateLock)
		{
			var statuses = _trackingState.Values.Select(state => new CDCTrackingStatus
			{
				EntityType = state.EntityType,
				CaptureInstance = GetCaptureInstanceName(state.EntityType),
				IsEnabled = state.IsEnabled,
				IsPaused = state.IsPaused,
				TotalProcessed = state.TotalProcessed,
				LastProcessedTime = state.LastProcessedTime,
				ConsecutiveErrors = state.ConsecutiveErrors,
				LastError = state.LastError,
				SyncStatus = state.SyncStatus
			}).ToList();

			return Task.FromResult((IReadOnlyCollection<CDCTrackingStatus>)statuses.AsReadOnly());
		}
	}

	/// <summary>
	/// Override to update pause state in memory.
	/// </summary>
	public override Task ResumeEntityTypeAsync(
	    string entityType,
	    CancellationToken cancellationToken = default)
	{
		lock (_stateLock)
		{
			if (_trackingState.TryGetValue(entityType, out var state))
			{
				state.IsPaused = false;
				state.SyncStatus = "Resumed";
				Logger.LogInformation("Resumed CDC processing for {EntityType}", entityType);
			}
			else
			{
				Logger.LogWarning("Entity type {EntityType} not found in tracking state", entityType);
			}
		}

		return Task.CompletedTask;
	}

	/// <summary>
	/// Override to update pause state in memory.
	/// </summary>
	public override Task PauseEntityTypeAsync(
	    string entityType,
	    CancellationToken cancellationToken = default)
	{
		lock (_stateLock)
		{
			if (_trackingState.TryGetValue(entityType, out var state))
			{
				state.IsPaused = true;
				state.SyncStatus = "Paused";
				Logger.LogInformation("Paused CDC processing for {EntityType}", entityType);
			}
			else
			{
				Logger.LogWarning("Entity type {EntityType} not found in tracking state", entityType);
			}
		}

		return Task.CompletedTask;
	}

	/// <summary>
	/// Internal state tracking for an entity type.
	/// </summary>
	private sealed class EntityTrackingState
	{
		public string EntityType { get; set; } = string.Empty;
		public bool IsEnabled { get; set; }
		public bool IsPaused { get; set; }
		public long TotalProcessed { get; set; }
		public DateTime? LastProcessedTime { get; set; }
		public int ConsecutiveErrors { get; set; }
		public string? LastError { get; set; }
		public string SyncStatus { get; set; } = string.Empty;
	}
}
