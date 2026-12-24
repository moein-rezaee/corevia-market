using CatalogService.Contracts.Events;
using EventBus.Abstractions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.Outbox;

/// <summary>
/// Delivers the outbox to the broker. A row is removed only after the broker accepted the event; a refusal or
/// exception keeps the row and retries it with a growing delay (2 s .. 5 min), so a broker outage delays events but
/// never loses them.
/// </summary>
internal sealed class ProductChangeOutboxPublisherHostedService(
	ProductChangeOutbox outbox,
	IEventBus eventBus,
	ILogger<ProductChangeOutboxPublisherHostedService> logger) : BackgroundService
{
	private const int BatchSize = 100;
	private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(1);
	private static readonly TimeSpan ErrorDelay = TimeSpan.FromSeconds(10);

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		if (!outbox.Enabled)
		{
			logger.LogInformation("Product change outbox is disabled; Change Tracking events are published directly.");
			return;
		}

		logger.LogInformation("Product change outbox publisher started.");
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				var due = await outbox.GetDueAsync(BatchSize, stoppingToken).ConfigureAwait(false);
				foreach (var item in due)
					await PublishOneAsync(item, stoppingToken).ConfigureAwait(false);

				await Task.Delay(due.Count == BatchSize ? TimeSpan.Zero : IdleDelay, stoppingToken).ConfigureAwait(false);
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception ex)
			{
				logger.LogError(ex, "Product change outbox pass failed; retrying shortly. Pending rows stay recorded.");
				await Task.Delay(ErrorDelay, stoppingToken).ConfigureAwait(false);
			}
		}
	}

	private async Task PublishOneAsync(PendingProductChange item, CancellationToken cancellationToken)
	{
		try
		{
			var accepted = await eventBus.PublishAsync(new CatalogProductChangedIntegrationEvent { ProductCode = item.ProductCode }, cancellationToken).ConfigureAwait(false);

			if (accepted)
			{
				await outbox.CompleteAsync(item, cancellationToken).ConfigureAwait(false);
				return;
			}

			await outbox.FailAsync(item, "The broker did not accept the event.", cancellationToken).ConfigureAwait(false);
			logger.LogWarning("Broker did not accept {Kind} for {ProductCode}; it stays in the outbox. Attempts={Attempts}", item.Kind, item.ProductCode, item.Attempts + 1);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			await outbox.FailAsync(item, ex.Message, cancellationToken).ConfigureAwait(false);
			logger.LogWarning(ex, "Publishing {Kind} for {ProductCode} failed; it stays in the outbox. Attempts={Attempts}", item.Kind, item.ProductCode, item.Attempts + 1);
		}
	}
}
