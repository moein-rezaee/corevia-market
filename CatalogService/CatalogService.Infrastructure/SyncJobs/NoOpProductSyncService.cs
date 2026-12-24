using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

/// <summary>
/// No-op product sync service for SepidarDB provider.
/// Since SepidarDB reads directly from database, no caching/syncing is needed.
/// </summary>
internal sealed class NoOpProductSyncService : IProductSyncService
{
	private readonly ILogger<NoOpProductSyncService> _logger;

	public NoOpProductSyncService(ILogger<NoOpProductSyncService> logger)
	{
		_logger = logger;
	}

	public Task SyncAsync(CancellationToken cancellationToken)
	{
		_logger.LogDebug("Product sync skipped - SepidarDB provider reads directly from database");
		return Task.CompletedTask;
	}
}
