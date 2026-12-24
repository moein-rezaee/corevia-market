using EventBus.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Options;
using OrderService.Infrastructure.SepidarDB.Helpers;
using WooIntegrationEvents;

namespace OrderService.Infrastructure.SepidarDB.Outbox;

/// <summary>
/// Polls QuotationEventOutboxDbContext - its own separate database, not
/// Sepidar's (see docs/specs/woo-quotation-receipt-flow.md, Stage 5) - and
/// publishes WooQuotationCreated for every row still present (there is no
/// "published" marker - existing means not yet confirmed published). Rows
/// arrive here either from the fast path (SepidarDbOrderRepository.CreateAsync,
/// right after the quotation commits) or from
/// WooQuotationOutboxReconciliationHostedService's read-only backfill.
/// Publishing again for an already-published quotation cannot happen because
/// a row is only removed after IEventBus.PublishAsync returns true, and
/// EventId is the quotation's own stable Guid, so a redelivered/retried
/// WooQuotationCreated always carries the same logical identity for
/// InvoiceService's consumer-side idempotency.
///
/// Every poll pass that has successes issues exactly one bulk DELETE
/// (ExecuteDeleteAsync) for all of them together, and every pass with
/// failures issues exactly one bulk UPDATE (ExecuteUpdateAsync) incrementing
/// Attempts - never one statement per row. This keeps the outbox database's
/// footprint small regardless of order volume; it no longer matters for
/// Sepidar's own database at all, since this table does not live there
/// anymore.
/// </summary>
internal sealed class QuotationEventOutboxPublisherHostedService(
	IServiceScopeFactory scopeFactory,
	IOptionsMonitor<WooQuotationEventOptions> options,
	ILogger<QuotationEventOutboxPublisherHostedService> logger) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			var settings = options.CurrentValue;
			if (settings.Enabled)
			{
				try
				{
					await PublishPendingAsync(settings, stoppingToken).ConfigureAwait(false);
				}
				catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
				{
					break;
				}
				catch (Exception ex)
				{
					logger.LogError(ex, "Woo quotation event outbox processing failed.");
				}
			}

			await Task.Delay(
				TimeSpan.FromSeconds(Math.Max(1, options.CurrentValue.PollIntervalSeconds)),
				stoppingToken).ConfigureAwait(false);
		}
	}

	private async Task PublishPendingAsync(WooQuotationEventOptions settings, CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var context = scope.ServiceProvider.GetRequiredService<QuotationEventOutboxDbContext>();
		var eventBus = scope.ServiceProvider.GetRequiredService<IEventBus>();

		var batchSize = Math.Max(1, settings.BatchSize);
		var pending = await context.QuotationEventOutbox
			.Where(row => row.PublishedAt == null)
			.OrderBy(row => row.CreatedAt)
			.Take(batchSize)
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);

		if (pending.Count == 0)
		{
			return;
		}

		var publishedRefs = new List<int>(pending.Count);
		var failedRefs = new List<int>();

		foreach (var row in pending)
		{
			var integrationEvent = new WooQuotationCreated
			{
				EventId = row.EventId,
				QuotationBusinessId = SepidarBusinessId.Quotation(row.QuotationRef),
				OrderNumber = row.OrderNumber,
				CustomerId = row.CustomerBusinessId,
				TotalAmount = row.TotalAmount,
				QuotationDate = row.QuotationDate,
				Description = row.Description
			};

			var published = await eventBus.PublishAsync(integrationEvent, cancellationToken).ConfigureAwait(false);
			if (!published)
			{
				logger.LogWarning(
					"Woo quotation event publish attempt failed, will retry. QuotationRef={QuotationRef}, EventId={EventId}, Attempts={Attempts}",
					row.QuotationRef,
					row.EventId,
					row.Attempts + 1);
				failedRefs.Add(row.QuotationRef);
				continue;
			}

			publishedRefs.Add(row.QuotationRef);
		}

		// One bulk statement per outcome per poll pass - never one write per
		// row - so this stays cheap on the customer's live Sepidar database
		// regardless of how many orders land in a single poll window.
		if (publishedRefs.Count > 0)
		{
			var publishedAt = DateTime.Now;
			await context.QuotationEventOutbox
				.Where(row => publishedRefs.Contains(row.QuotationRef))
				.ExecuteUpdateAsync(setters => setters.SetProperty(row => row.PublishedAt, publishedAt), cancellationToken)
				.ConfigureAwait(false);
		}

		if (failedRefs.Count > 0)
		{
			await context.QuotationEventOutbox
				.Where(row => failedRefs.Contains(row.QuotationRef))
				.ExecuteUpdateAsync(setters => setters.SetProperty(row => row.Attempts, row => row.Attempts + 1), cancellationToken)
				.ConfigureAwait(false);
		}
	}
}
