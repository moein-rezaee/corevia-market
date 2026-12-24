using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Options;

namespace OrderService.Infrastructure.SepidarDB.Outbox;

/// <summary>
/// Creates the Corevia-owned "CoreviaShared" database and its WooOutbox schema
/// at startup, the same way IdentityService creates its own database
/// (see IdentityService DbInitializer.EnsureSqlServerDatabaseExistsAsync), so a
/// fresh customer install needs no manual provisioning. It runs before the
/// publisher and reconciliation services are started (hosted services start in
/// registration order). Failure is logged, not fatal: the order write path calls
/// QuotationEventOutboxStore.EnsureTableAsync again, which retries creation.
/// </summary>
internal sealed class CoreviaSharedDatabaseInitializer(
	IServiceScopeFactory scopeFactory,
	IOptionsMonitor<WooQuotationEventOptions> options,
	ILogger<CoreviaSharedDatabaseInitializer> logger) : IHostedService
{
	public async Task StartAsync(CancellationToken cancellationToken)
	{
		if (!options.CurrentValue.Enabled)
		{
			return;
		}

		try
		{
			using var scope = scopeFactory.CreateScope();
			var store = scope.ServiceProvider.GetRequiredService<QuotationEventOutboxStore>();
			await store.EnsureTableAsync(cancellationToken).ConfigureAwait(false);
			logger.LogInformation("CoreviaShared database and WooOutbox schema are ready.");
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "CoreviaShared database initialization failed; it will be retried on the next quotation write.");
		}
	}

	public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
