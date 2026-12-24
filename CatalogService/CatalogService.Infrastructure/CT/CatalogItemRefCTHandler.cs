using CatalogService.Infrastructure.Outbox;
using Corevia.Kit.CT.Abstractions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.CT;

/// <summary>
/// Handler for a tracked table that is not the item row but refers to an item: the price rows
/// (<c>SLS.PriceNoteItem</c>) and, for a customer whose stock lives in a custom table, that stock-source table
/// (ItPaj: <c>INV.ItemPropertyAmount</c>). Without tracking those tables a price or stock edit never produced an
/// event. Every changed row announces the product it belongs to, once per batch of changes.
/// </summary>
internal sealed class CatalogItemRefCTHandler(
    string entityType,
    string itemIdColumn,
    IProductChangePublisher changePublisher,
    IConfiguration configuration,
    ILogger<CatalogItemRefCTHandler> logger,
    Func<int, CancellationToken, Task<string?>>? itemCodeLoader = null) : IChangeTrackingChangeHandler
{
    private readonly Func<int, CancellationToken, Task<string?>> _loadItemCode =
        itemCodeLoader ?? ((itemRef, token) => LoadItemCodeAsync(configuration, itemRef, token));

    public string EntityType => entityType;

    public async Task<int> HandleChangesAsync(
        IReadOnlyCollection<ChangeTrackingChange> changes,
        CancellationToken cancellationToken = default)
    {
        var processed = 0;
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var change in changes)
        {
            if (cancellationToken.IsCancellationRequested) break;
            // A deleted price row has no current row to read; the safety-valve batch covers that case.
            if (change.Operation == ChangeTrackingOperation.Delete) continue;
            if (!change.Data.TryGetValue(itemIdColumn, out var raw) || raw is null) continue;

            var code = await _loadItemCode(Convert.ToInt32(raw), cancellationToken);
            if (string.IsNullOrWhiteSpace(code)) continue;
            codes.Add(code.Trim());
            processed++;
        }

        if (codes.Count > 0)
        {
            // Throws when the announcement is not durable, so the position does not move past these changes.
            await changePublisher.PublishChangedAsync(codes, cancellationToken);
            logger.LogDebug("{EntityType} changes recorded for {Count} product(s).", entityType, codes.Count);
        }

        return processed;
    }

    private static async Task<string?> LoadItemCodeAsync(IConfiguration configuration, int itemRef, CancellationToken cancellationToken)
    {
        var host = configuration["SQLSERVER_HOST"] ?? "sqlserver";
        var port = configuration["SQLSERVER_PORT"] ?? "1433";
        var user = configuration["SQLSERVER_USER"] ?? "sa";
        var password = configuration["SQLSERVER_PASSWORD"];
        var database = configuration["SQLSERVER_DB"] ?? "sepidarDB";
        var configured = configuration.GetConnectionString("DefaultConnection");
        var connectionString = !string.IsNullOrWhiteSpace(configured)
            ? configured
            : string.IsNullOrWhiteSpace(password)
                ? null
                : $"Server={host},{port};Database={database};User Id={user};Password={password};TrustServerCertificate=true;";
        if (connectionString is null) return null;

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT TOP 1 Code FROM INV.Item WHERE ItemID = @itemRef;", connection);
        command.Parameters.AddWithValue("@itemRef", itemRef);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value as string;
    }
}
