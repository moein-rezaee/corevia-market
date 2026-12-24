using Corevia.Kit.CT.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.Outbox;

/// <summary>
/// Knows when each Change Tracking feed was last polled. SQL Server keeps tracking information only for the
/// retention period (1 minute here), so if the poller was stopped or stalled for longer - a restart, a deployment,
/// a database outage - changes made meanwhile are gone from the feed. The last poll time is kept in CoreviaShared,
/// so a gap that spans a restart is noticed too; the answer is a resync request, i.e. the safety-valve batch on
/// demand instead of waiting for the next scheduled one.
/// </summary>
internal sealed class CtPollGapMonitor(ProductChangeOutbox outbox, IConfiguration configuration, ILogger<CtPollGapMonitor> logger)
{
	private static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(15);
	private readonly Dictionary<string, DateTime> _lastPoll = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, DateTime> _lastSaved = new(StringComparer.OrdinalIgnoreCase);
	private readonly SemaphoreSlim _gate = new(1, 1);

	private TimeSpan Threshold =>
		TimeSpan.FromMinutes(int.TryParse(configuration["CT:RetentionMinutes"], out var minutes) && minutes > 0 ? minutes : 1) + TimeSpan.FromSeconds(15);

	public async Task BeforePollAsync(string entityType, CancellationToken cancellationToken)
	{
		if (!outbox.Enabled) return;
		await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
		try
		{
			var now = DateTime.UtcNow;
			if (!_lastPoll.TryGetValue(entityType, out var previous))
			{
				var persisted = await outbox.GetLastPollAsync(entityType, cancellationToken).ConfigureAwait(false);
				if (persisted is { } stored) previous = stored;
				else previous = now;
			}

			var gap = now - previous;
			if (gap > Threshold)
			{
				logger.LogWarning(
					"Change Tracking feed '{EntityType}' was not polled for {GapSeconds:0} s (retention allows {ThresholdSeconds:0} s); changes may have been missed; the next scheduled batch corrects them.",
					entityType, gap.TotalSeconds, Threshold.TotalSeconds);
			}

			_lastPoll[entityType] = now;
			if (!_lastSaved.TryGetValue(entityType, out var saved) || now - saved >= SaveEvery || gap > Threshold)
			{
				await outbox.SaveLastPollAsync(entityType, cancellationToken).ConfigureAwait(false);
				_lastSaved[entityType] = now;
			}
		}
		finally
		{
			_gate.Release();
		}
	}
}

/// <summary>Decorates the kit's reader so every poll first checks for a feed gap.</summary>
internal sealed class GapAwareChangeTrackingReader(IChangeTrackingReader inner, CtPollGapMonitor monitor) : IChangeTrackingReader
{
	public Task<ChangeTrackingSetupResult> EnsureReadyAsync(IEnumerable<string> entityTypes, CancellationToken cancellationToken = default)
		=> inner.EnsureReadyAsync(entityTypes, cancellationToken);

	public async Task<IReadOnlyCollection<ChangeTrackingChange>> GetPendingChangesAsync(string entityType, int batchSize, CancellationToken cancellationToken = default)
	{
		await monitor.BeforePollAsync(entityType, cancellationToken).ConfigureAwait(false);
		return await inner.GetPendingChangesAsync(entityType, batchSize, cancellationToken).ConfigureAwait(false);
	}

	public Task UpdateTrackingPositionAsync(string entityType, byte[] version, int processedCount, CancellationToken cancellationToken = default)
		=> inner.UpdateTrackingPositionAsync(entityType, version, processedCount, cancellationToken);
}
