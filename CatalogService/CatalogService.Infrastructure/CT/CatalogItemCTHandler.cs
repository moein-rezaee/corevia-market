using CatalogService.Contracts.Events;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Outbox;
using Corevia.Kit.CT.Abstractions;
using EventBus.Abstractions;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.CT;

internal sealed class CatalogItemCTHandler(
    IEventBus eventBus,
    IProductChangePublisher changePublisher,
    IProductMediaResolver mediaResolver,
    ILogger<CatalogItemCTHandler> logger) : IChangeTrackingChangeHandler
{
    public string EntityType => "Item";

    public async Task<int> HandleChangesAsync(
        IReadOnlyCollection<ChangeTrackingChange> changes,
        CancellationToken cancellationToken = default)
    {
        var processed = 0;
        foreach (var change in changes)
        {
            if (cancellationToken.IsCancellationRequested) break;
            if (change.Operation == ChangeTrackingOperation.Delete)
            {
                logger.LogDebug("Skipping deleted Item CT change {EntityId}; CT has no current row to publish.", change.EntityId);
                continue;
            }

            try
            {
                var code = GetString(change.Data, "Code");
                var title = GetString(change.Data, "Title") ?? GetString(change.Data, "Name");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(title))
                {
                    logger.LogWarning("Skipped Item CT change {EntityId}; its current row has no code or title.", change.EntityId);
                    continue;
                }

                var stock = GetDecimal(change.Data, "TotalInventory")
                    ?? GetDecimal(change.Data, "Remain")
                    ?? GetDecimal(change.Data, "Inventory")
                    ?? GetDecimal(change.Data, "Quantity")
                    ?? 0;
                var price = GetDecimal(change.Data, "ConsumerFee") ?? GetDecimal(change.Data, "Price") ?? 0;
                var imageUrl = await ResolvePrimaryImageUrlAsync(code, cancellationToken);

                if (change.Operation == ChangeTrackingOperation.Insert)
                {
                    await eventBus.PublishAsync(new CatalogProductCreatedIntegrationEvent
                    {
                        ProductTitle = title.Trim(), ProductCode = code.Trim(), Price = price,
                        Stock = Convert.ToInt32(decimal.Truncate(stock)), ImageUrl = imageUrl
                    }, cancellationToken);
                }
                else
                {
                    await eventBus.PublishAsync(new CatalogProductUpdatedIntegrationEvent
                    {
                        ProductTitle = title.Trim(), ProductCode = code.Trim(), Price = price,
                        Stock = Convert.ToInt32(decimal.Truncate(stock)), ImageUrl = imageUrl
                    }, cancellationToken);
                }

                // Durable first (CoreviaShared outbox when enabled): if this cannot be recorded the exception
                // leaves the loop, so the Change Tracking position is not moved past an unrecorded change.
                await changePublisher.PublishChangedAsync([code], cancellationToken);
                processed++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed to process Item CT change for EntityId {EntityId}", change.EntityId);
                // Recording the change is what protects it from being lost; anything else is best effort.
                if (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) throw;
            }
        }
        return processed;
    }

    private async Task<string?> ResolvePrimaryImageUrlAsync(string code, CancellationToken cancellationToken)
    {
        try
        {
            var media = await mediaResolver.GetCachedAsync(code, cancellationToken)
                ?? await mediaResolver.ResolveAndCacheAsync(code, cancellationToken);
            return media.Select(item => item.Url).FirstOrDefault(url => !string.IsNullOrWhiteSpace(url))?.Trim();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to resolve product image for code {ProductCode}", code);
            return null;
        }
    }

    private static decimal? GetDecimal(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) && value is not null ? Convert.ToDecimal(value) : null;

    private static string? GetString(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) ? value?.ToString() : null;
}
