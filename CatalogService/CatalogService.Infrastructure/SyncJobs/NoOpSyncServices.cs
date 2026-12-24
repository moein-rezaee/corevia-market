using System.Threading;
using System.Threading.Tasks;
using CatalogService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SyncJobs;

/// <summary>
/// No-op sync services for SepidarDB provider.
/// Since SepidarDB reads directly from database, no caching/syncing is needed.
/// </summary>
internal sealed class NoOpUnitSyncService : IUnitSyncService
{
	private readonly ILogger<NoOpUnitSyncService> _logger;

	public NoOpUnitSyncService(ILogger<NoOpUnitSyncService> logger)
	{
		_logger = logger;
	}

	public Task SyncUnitsAsync(CancellationToken cancellationToken)
	{
		_logger.LogDebug("Unit sync skipped - SepidarDB provider reads directly from database");
		return Task.CompletedTask;
	}
}

internal sealed class NoOpCurrencySyncService : ICurrencySyncService
{
	private readonly ILogger<NoOpCurrencySyncService> _logger;

	public NoOpCurrencySyncService(ILogger<NoOpCurrencySyncService> logger)
	{
		_logger = logger;
	}

	public Task SyncCurrenciesAsync(CancellationToken cancellationToken)
	{
		_logger.LogDebug("Currency sync skipped - SepidarDB provider reads directly from database");
		return Task.CompletedTask;
	}
}

internal sealed class NoOpStockSyncService : IStockSyncService
{
	private readonly ILogger<NoOpStockSyncService> _logger;

	public NoOpStockSyncService(ILogger<NoOpStockSyncService> logger)
	{
		_logger = logger;
	}

	public Task SyncStocksAsync(CancellationToken cancellationToken)
	{
		_logger.LogDebug("Stock sync skipped - SepidarDB provider reads directly from database");
		return Task.CompletedTask;
	}
}

internal sealed class NoOpSaleTypeSyncService : ISaleTypeSyncService
{
	private readonly ILogger<NoOpSaleTypeSyncService> _logger;

	public NoOpSaleTypeSyncService(ILogger<NoOpSaleTypeSyncService> logger)
	{
		_logger = logger;
	}

	public Task SyncSaleTypesAsync(CancellationToken cancellationToken)
	{
		_logger.LogDebug("SaleType sync skipped - SepidarDB provider reads directly from database");
		return Task.CompletedTask;
	}
}

internal sealed class NoOpItemSyncService : IItemSyncService
{
	private readonly ILogger<NoOpItemSyncService> _logger;

	public NoOpItemSyncService(ILogger<NoOpItemSyncService> logger)
	{
		_logger = logger;
	}

	public Task SyncItemsAsync(CancellationToken cancellationToken)
	{
		_logger.LogDebug("Item sync skipped - SepidarDB provider reads directly from database");
		return Task.CompletedTask;
	}
}

internal sealed class NoOpPriceSyncService : IPriceSyncService
{
	private readonly ILogger<NoOpPriceSyncService> _logger;

	public NoOpPriceSyncService(ILogger<NoOpPriceSyncService> logger)
	{
		_logger = logger;
	}

	public Task SyncAsync(CancellationToken cancellationToken)
	{
		_logger.LogDebug("Price sync skipped - SepidarDB provider reads directly from database");
		return Task.CompletedTask;
	}
}
