using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Options;
using OrderService.Infrastructure.SepidarDB.Data;
using OrderService.Infrastructure.SepidarDB.Helpers;
using OrderService.Infrastructure.SepidarDB.Models;

namespace OrderService.Infrastructure.SepidarDB.Outbox;

/// <summary>
/// Safety net for the fast path's best-effort outbox write (see
/// SepidarDbOrderRepository.CreateAsync). Every pass issues exactly one
/// read-only, untracked query against Sepidar's own SLS.Quotation - no write,
/// no transaction - for Woo-origin quotations (identified by the same
/// GATEWAY marker convention WooQuotationReceiptHandler reads) created
/// inside a bounded, recent window, then inserts a row in the separate
/// outbox database for any of them missing one. This is the only remaining
/// touchpoint with the customer's Sepidar database for this whole mechanism,
/// and it stays within the SELECT-only boundary that already applies
/// everywhere else in this repository. See
/// docs/specs/woo-quotation-receipt-flow.md, Stage 5.
/// </summary>
internal sealed class WooQuotationOutboxReconciliationHostedService(
	IServiceScopeFactory scopeFactory,
	IOptionsMonitor<WooQuotationEventOptions> options,
	ILogger<WooQuotationOutboxReconciliationHostedService> logger) : BackgroundService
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
					await ReconcileAsync(settings, stoppingToken).ConfigureAwait(false);
				}
				catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
				{
					break;
				}
				catch (Exception ex)
				{
					logger.LogError(ex, "Woo quotation outbox reconciliation pass failed.");
				}
			}

			await Task.Delay(
				TimeSpan.FromSeconds(Math.Max(30, options.CurrentValue.ReconciliationIntervalSeconds)),
				stoppingToken).ConfigureAwait(false);
		}
	}

	private async Task ReconcileAsync(WooQuotationEventOptions settings, CancellationToken cancellationToken)
	{
		using var scope = scopeFactory.CreateScope();
		var sepidarContext = scope.ServiceProvider.GetRequiredService<SepidarDbContext>();
		var outboxContext = scope.ServiceProvider.GetRequiredService<QuotationEventOutboxDbContext>();
		var outboxStore = scope.ServiceProvider.GetRequiredService<QuotationEventOutboxStore>();

		var now = DateTime.Now;
		var lookbackStart = now.AddHours(-Math.Max(1, settings.ReconciliationLookbackHours));
		var graceCutoff = now.AddMinutes(-Math.Max(0, settings.ReconciliationGraceMinutes));
		var marker = settings.GatewayMarkerKey;

		// Published rows are kept (PublishedAt set) so the pass below does not mistake
		// them for missed ones; they are only purged once they are older than the
		// lookback window plus a margin, i.e. once no pass can select them again.
		var purgeBefore = lookbackStart.AddHours(-2);
		await outboxContext.QuotationEventOutbox
			.Where(row => row.PublishedAt != null && row.CreatedAt < purgeBefore)
			.ExecuteDeleteAsync(cancellationToken)
			.ConfigureAwait(false);

		// Read-only, untracked, no transaction opened - see class summary.
		// SLS.Quotation has no header description column: the pre-invoice description
		// (with its GATEWAY marker) is stored on the first quotation line, so the marker
		// is matched against the lowest-RowId line of each quotation.
		var candidates = await (
				from q in sepidarContext.Quotations.AsNoTracking()
				where q.CreationDate >= lookbackStart && q.CreationDate <= graceCutoff
				let firstLineDescription = sepidarContext.QuotationItems
					.Where(item => item.QuotationRef == q.QuotationId)
					.OrderBy(item => item.RowId)
					.Select(item => item.Description)
					.FirstOrDefault()
				where firstLineDescription != null && firstLineDescription.Contains(marker)
				select new { Quotation = q, Description = firstLineDescription })
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);

		if (candidates.Count == 0)
		{
			return;
		}

		var existingRefs = await outboxContext.QuotationEventOutbox
			.Select(row => row.QuotationRef)
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);
		var existingRefSet = existingRefs.ToHashSet();

		var backfilled = 0;
		foreach (var candidate in candidates)
		{
			var quotation = candidate.Quotation;
			if (existingRefSet.Contains(quotation.QuotationId))
			{
				continue;
			}

			if (!Guid.TryParse(quotation.Guid, out var eventId))
			{
				logger.LogWarning(
					"Skipping outbox reconciliation for quotation with unparsable Guid. QuotationRef={QuotationRef}",
					quotation.QuotationId);
				continue;
			}

			var inserted = await outboxStore.TryInsertAsync(new QuotationEventOutboxEntity
			{
				QuotationRef = quotation.QuotationId,
				EventId = eventId,
				OrderNumber = quotation.Number,
				CustomerBusinessId = quotation.CustomerPartyRef > 0
					? SepidarBusinessId.Customer(quotation.CustomerPartyRef)
					: null,
				Description = candidate.Description,
				TotalAmount = quotation.PriceInBaseCurrency,
				QuotationDate = quotation.Date,
				CreatedAt = quotation.CreationDate
			}, cancellationToken).ConfigureAwait(false);

			if (inserted)
			{
				backfilled++;
			}
		}

		if (backfilled > 0)
		{
			logger.LogWarning(
				"Woo quotation outbox reconciliation backfilled {Count} row(s) the fast path missed.",
				backfilled);
		}
	}
}
