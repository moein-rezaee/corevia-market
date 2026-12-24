using CDCExtension.Abstractions;
using CDCExtension.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CDCExtension.Services;

/// <summary>
/// Background service that polls CDC tables and dispatches changes to handlers.
/// </summary>
public sealed class CDCPollingService(
	    IServiceScopeFactory scopeFactory,
	    IOptions<CDCOptions> options,
	    CDCEntityMappingRegistry registry,
	    ILogger<CDCPollingService> logger) : BackgroundService
{
	private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
	private readonly ILogger<CDCPollingService> _logger = logger;
	private readonly CDCOptions _options = options.Value;
	private readonly CDCEntityMappingRegistry _registry = registry;

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		if (!_options.Enabled)
		{
			_logger.LogInformation("CDC is disabled. CDCPollingService will not run.");
			return;
		}

		var entityTypes = _registry.GetEntityTypes()
		    .Where(et => _options.EntityTypes.GetValueOrDefault(et, true))
		    .ToList();

		if (entityTypes.Count == 0)
		{
			_logger.LogWarning("No entity types configured for CDC polling.");
			return;
		}

		_logger.LogInformation(
		    "CDCPollingService starting. PollingInterval: {Interval}ms, EntityTypes: {Types}",
		    _options.PollingIntervalMs,
		    string.Join(", ", entityTypes));

		// Wait for initial startup
		await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

		// Handle RunInitialSync
		if (_options.RunInitialSync)
		{
			_logger.LogInformation("RunInitialSync is enabled. Running initial sync...");
			await RunInitialSyncAsync(entityTypes, stoppingToken);
		}

		// Setup CDC if needed
		if (_options.AutoEnableCDC)
		{
			await EnsureCDCEnabledAsync(entityTypes, stoppingToken);
		}

		// Main polling loop
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				await PollAllEntityTypesAsync(entityTypes, stoppingToken);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				_logger.LogError(ex, "Error during CDC polling cycle");
			}

			await Task.Delay(_options.PollingIntervalMs, stoppingToken);
		}
	}

	private async Task RunInitialSyncAsync(IReadOnlyCollection<string> entityTypes, CancellationToken cancellationToken)
	{
		using var scope = _scopeFactory.CreateScope();
		var handlers = scope.ServiceProvider.GetServices<ICDCChangeHandler>().ToList();

		foreach (var entityType in entityTypes)
		{
			if (cancellationToken.IsCancellationRequested) break;

			var handler = handlers.FirstOrDefault(h =>
			    h.EntityType.Equals(entityType, StringComparison.OrdinalIgnoreCase));

			if (handler is IInitialSyncHandler syncHandler)
			{
				try
				{
					_logger.LogInformation("Running initial sync for {EntityType}...", entityType);
					await syncHandler.RunInitialSyncAsync(cancellationToken);
					_logger.LogInformation("Initial sync completed for {EntityType}", entityType);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Error during initial sync for {EntityType}", entityType);
				}
			}
		}
	}

	private async Task EnsureCDCEnabledAsync(IReadOnlyCollection<string> entityTypes, CancellationToken cancellationToken)
	{
		using var scope = _scopeFactory.CreateScope();
		var cdcReader = scope.ServiceProvider.GetService<ICDCReader>();

		if (cdcReader == null)
		{
			_logger.LogWarning("No ICDCReader registered. Skipping CDC setup.");
			return;
		}

		var result = await cdcReader.EnsureCDCEnabledAsync(entityTypes, cancellationToken);

		if (!result.Success)
		{
			_logger.LogError("CDC setup failed: {Message}. Errors: {Errors}",
			    result.Message, string.Join(", ", result.Errors));
		}
		else
		{
			_logger.LogInformation("CDC setup completed: {Message}", result.Message);
		}
	}

	private async Task PollAllEntityTypesAsync(IReadOnlyCollection<string> entityTypes, CancellationToken cancellationToken)
	{
		using var scope = _scopeFactory.CreateScope();
		var cdcReader = scope.ServiceProvider.GetService<ICDCReader>();
		var handlers = scope.ServiceProvider.GetServices<ICDCChangeHandler>().ToList();

		if (cdcReader == null)
		{
			_logger.LogWarning("No ICDCReader registered. Skipping CDC polling.");
			return;
		}

		foreach (var entityType in entityTypes)
		{
			if (cancellationToken.IsCancellationRequested) break;

			try
			{
				var handler = handlers.FirstOrDefault(h =>
				    h.EntityType.Equals(entityType, StringComparison.OrdinalIgnoreCase));

				if (handler == null)
				{
					if (_options.EnableDetailedLogging)
					{
						_logger.LogDebug("No handler registered for entity type {EntityType}", entityType);
					}
					continue;
				}

				var changes = await cdcReader.GetPendingChangesAsync(entityType, _options.BatchSize, cancellationToken);

				if (changes.Count == 0) continue;

				if (_options.EnableDetailedLogging)
				{
					_logger.LogDebug("Processing {Count} changes for {EntityType}", changes.Count, entityType);
				}

				var processedCount = await handler.HandleChangesAsync(changes, cancellationToken);

				var lastChange = changes.LastOrDefault();
				if (lastChange != null)
				{
					await cdcReader.UpdateTrackingPositionAsync(entityType, lastChange.Lsn, processedCount, cancellationToken);
				}

				_logger.LogInformation("Processed {Count}/{Total} changes for {EntityType}",
				    processedCount, changes.Count, entityType);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error processing CDC changes for {EntityType}", entityType);
				await cdcReader.RecordErrorAsync(entityType, ex.Message, cancellationToken);
			}

			// Small delay between entity types
			if (_options.BatchDelayMs > 0)
			{
				await Task.Delay(_options.BatchDelayMs, cancellationToken);
			}
		}
	}
}

/// <summary>
/// Optional interface for handlers that support initial sync.
/// </summary>
public interface IInitialSyncHandler
{
	/// <summary>
	/// Run initial sync for all existing data.
	/// </summary>
	Task RunInitialSyncAsync(CancellationToken cancellationToken = default);
}
