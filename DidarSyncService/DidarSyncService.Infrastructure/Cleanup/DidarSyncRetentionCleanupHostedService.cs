using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.Cleanup;

internal sealed class DidarSyncRetentionCleanupHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<DidarSyncOptions> options,
    ILogger<DidarSyncRetentionCleanupHostedService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly DidarRuntimeCleanupOptions _options = options.Value.Cleanup;
    private readonly ILogger<DidarSyncRetentionCleanupHostedService> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("DidarSync retention cleanup is disabled");
            return;
        }

        if (_options.RunOnStartup)
        {
            await RunCleanupAsync(stoppingToken).ConfigureAwait(false);
        }

        var interval = TimeSpan.FromHours(Math.Max(_options.IntervalHours, 1));
        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            await RunCleanupAsync(stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task RunCleanupAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<DidarSyncDbContext>();
            var now = DateTimeOffset.UtcNow;

            var productSnapshotCutoff = now.AddDays(-Math.Max(_options.ProductSnapshotRetentionDays, 1));
            var productHistoryCutoff = now.AddDays(-Math.Max(_options.ProductHistoryRetentionDays, 1));
            var orderHistoryCutoff = now.AddDays(-Math.Max(_options.OrderHistoryRetentionDays, 1));
            var webhookHistoryCutoff = now.AddDays(-Math.Max(_options.WebhookHistoryRetentionDays, 1));
            var outboxCutoff = now.AddDays(-Math.Max(_options.OutboxRetentionDays, 1));

            var productDeleted = await DeleteInBatchesAsync(dbContext.ProductSyncHistories
                .Where(h => h.CompletedAt != null && h.CompletedAt < productHistoryCutoff)
                .OrderBy(h => h.CompletedAt), cancellationToken)
                .ConfigureAwait(false);

            var orderDeleted = await DeleteInBatchesAsync(dbContext.OrderSyncHistories
                .Where(h =>
                    h.CompletedAt != null &&
                    h.CompletedAt < orderHistoryCutoff &&
                    (h.Status != OrderSyncStatus.Success ||
                     dbContext.OrderSyncHistories.Any(newer =>
                         newer.DidarOrderId == h.DidarOrderId &&
                         newer.Status == OrderSyncStatus.Success &&
                         newer.StartedAt > h.StartedAt)))
                .OrderBy(h => h.CompletedAt), cancellationToken)
                .ConfigureAwait(false);

            var webhookDeleted = await DeleteInBatchesAsync(dbContext.WebhookHistories
                .Where(h => h.ReceivedAt < webhookHistoryCutoff)
                .OrderBy(h => h.ReceivedAt), cancellationToken)
                .ConfigureAwait(false);

            var outboxDeleted = await DeleteInBatchesAsync(dbContext.SyncOutboxItems
                .Where(o =>
                    o.CompletedAt != null &&
                    o.CompletedAt < outboxCutoff &&
                    o.Status == SyncOutboxStatus.Succeeded)
                .OrderBy(o => o.CompletedAt), cancellationToken)
                .ConfigureAwait(false);

            var snapshotProjectionsDeleted = await DeleteInBatchesAsync(dbContext.ProductProjections
                .Where(p => dbContext.ProductSnapshots.Any(s =>
                    s.Id == p.SnapshotId && !s.IsActive && s.StartedAt < productSnapshotCutoff))
                .OrderBy(p => p.SnapshotId), cancellationToken)
                .ConfigureAwait(false);

            var snapshotsDeleted = await DeleteInBatchesAsync(dbContext.ProductSnapshots
                .Where(s => !s.IsActive && s.StartedAt < productSnapshotCutoff)
                .OrderBy(s => s.StartedAt), cancellationToken)
                .ConfigureAwait(false);

            _logger.LogInformation(
                "DidarSync retention cleanup completed. ProductHistory={ProductHistory}, OrderHistory={OrderHistory}, WebhookHistory={WebhookHistory}, Outbox={Outbox}, SnapshotProjections={SnapshotProjections}, ProductSnapshots={ProductSnapshots}",
                productDeleted,
                orderDeleted,
                webhookDeleted,
                outboxDeleted,
                snapshotProjectionsDeleted,
                snapshotsDeleted);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DidarSync retention cleanup failed: {Message}", ex.Message);
        }
    }

    private async Task<int> DeleteInBatchesAsync<TEntity>(IQueryable<TEntity> query, CancellationToken cancellationToken)
        where TEntity : class
    {
        var batchSize = Math.Clamp(_options.BatchSize, 1, 10_000);
        var delay = TimeSpan.FromMilliseconds(Math.Clamp(_options.BatchDelayMilliseconds, 0, 5_000));
        var totalDeleted = 0;

        while (true)
        {
            var deleted = await query.Take(batchSize).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            totalDeleted += deleted;
            if (deleted < batchSize)
            {
                return totalDeleted;
            }

            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
