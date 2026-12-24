using CatalogService.Contracts.Events;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.Outbox;
using Corevia.Kit.CT.Abstractions;
using EventBus.Abstractions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.CT;

internal sealed class CatalogItemStockSummaryCTHandler(
    IEventBus eventBus,
    IProductChangePublisher changePublisher,
    IProductMediaResolver mediaResolver,
    IConfiguration configuration,
    ILogger<CatalogItemStockSummaryCTHandler> logger,
    Func<int, CancellationToken, Task<(string Code, string Title, decimal Price)?>>? itemSnapshotLoader = null) : IChangeTrackingChangeHandler
{
    private readonly Func<int, CancellationToken, Task<(string Code, string Title, decimal Price)?>> _loadItemSnapshot =
        itemSnapshotLoader ?? ((itemRef, token) => LoadItemSnapshotCoreAsync(configuration, itemRef, token));

    public string EntityType => "ItemStockSummary";

    public async Task<int> HandleChangesAsync(
        IReadOnlyCollection<ChangeTrackingChange> changes,
        CancellationToken cancellationToken = default)
    {
        var processed = 0;
        var changedPublished = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var change in changes)
        {
            if (cancellationToken.IsCancellationRequested) break;
            if (change.Operation == ChangeTrackingOperation.Delete) continue;

            try
            {
                var quantity = GetDecimal(change.Data, "Quantity")
                    ?? GetDecimal(change.Data, "SaleWithReserveQuantity")
                    ?? 0;
                var itemRef = GetInt(change.Data, "ItemRef");
                if (!itemRef.HasValue) continue;
                var item = await _loadItemSnapshot(itemRef.Value, cancellationToken);
                if (item is null) continue;

                // Every stock change - including a product selling out (quantity 0) - is a product change that the
                // sync must see in real time. Before, only a positive quantity published anything, and only
                // "became available", which the sync does not consume, so stock changes never reached WooCommerce
                // until the next batch. One event per product per batch of changes.
                if (changedPublished.Add(item.Value.Code))
                    await changePublisher.PublishChangedAsync([item.Value.Code], cancellationToken);

                if (quantity <= 0)
                {
                    processed++;
                    continue;
                }

                var imageUrl = await ResolvePrimaryImageUrlAsync(item.Value.Code, cancellationToken);

                // CT intentionally exposes only the current row. A positive current
                // quantity is the business signal; no before-image is retained.
                await eventBus.PublishAsync(new CatalogProductBecameAvailableIntegrationEvent
                {
                    ProductTitle = item.Value.Title,
                    ProductCode = item.Value.Code,
                    Price = item.Value.Price,
                    Stock = Convert.ToInt32(decimal.Truncate(quantity)),
                    ImageUrl = imageUrl
                }, cancellationToken);
                processed++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed to process ItemStockSummary CT change for EntityId {EntityId}", change.EntityId);
                // A database error means the change was not recorded; leave the loop so the position stays put and it is retried.
                if (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) throw;
            }
        }
        return processed;
    }

    private static async Task<(string Code, string Title, decimal Price)?> LoadItemSnapshotCoreAsync(IConfiguration configuration, int itemRef, CancellationToken cancellationToken)
    {
        var connectionString = ResolveSqlConnectionString(configuration);
        if (string.IsNullOrWhiteSpace(connectionString)) return null;
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        const string sql = "SELECT TOP 1 Code, Title FROM INV.Item WHERE ItemID = @itemRef;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@itemRef", itemRef);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return (reader.GetString(0).Trim(), reader.GetString(1).Trim(), 0m);
    }

    private static string? ResolveSqlConnectionString(IConfiguration configuration)
    {
        var configured = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(configured)) return configured;
        var host = configuration["SQLSERVER_HOST"] ?? "sqlserver";
        var port = configuration["SQLSERVER_PORT"] ?? "1433";
        var user = configuration["SQLSERVER_USER"] ?? "sa";
        var password = configuration["SQLSERVER_PASSWORD"];
        var database = configuration["SQLSERVER_DB"] ?? "sepidarDB";
        return string.IsNullOrWhiteSpace(password) ? null : $"Server={host},{port};Database={database};User Id={user};Password={password};TrustServerCertificate=true;";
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

    private static int? GetInt(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) && value is not null ? Convert.ToInt32(value) : null;
}
