using System.Buffers.Binary;
using System.Data;
using System.Globalization;
using CDCExtension.Abstractions;
using CDCExtension.Core;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlServerConnection;
using CDCChangeRecord = CDCExtension.Abstractions.CDCChange;

namespace CDCExtension.Services;

/// <summary>
/// SQL Server Change Tracking reader for editions, such as Express, that do not
/// support SQL Server Change Data Capture. It exposes the same CDCChange port so
/// existing handlers and event contracts remain unchanged.
/// </summary>
public sealed class SqlServerChangeTrackingReader(
    CDCEntityMappingRegistry registry,
    IOptions<CDCOptions> options,
    IConfiguration configuration,
    ILogger<SqlServerChangeTrackingReader> logger) : BaseCDCReader(registry, options, logger)
{
    private static readonly byte[] ZeroVersion = new byte[10];
    private readonly ILogger<SqlServerChangeTrackingReader> _logger = logger;
    private readonly string _connectionString = BuildConnectionString(configuration);
    private readonly Dictionary<string, long> _versions = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _readyEntities = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _stateLock = new();

    public override async Task<bool> CheckCDCEnabledAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return await IsChangeTrackingEnabledAsync(connection, cancellationToken);
    }

    public override async Task<CDCSetupResult> EnsureCDCEnabledAsync(
        IEnumerable<string> enabledEntityTypes,
        CancellationToken cancellationToken = default)
    {
        var entityTypes = enabledEntityTypes.ToList();
        var enabledNow = new List<string>();
        var alreadyEnabled = new List<string>();
        var failed = new List<string>();
        var errors = new List<string>();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var databaseEnabled = await IsChangeTrackingEnabledAsync(connection, cancellationToken);
        if (!databaseEnabled)
        {
            if (!Options.AutoEnableCDC)
            {
                return SetupResult(false, entityTypes, [], [], entityTypes,
                    ["SQL Server Change Tracking is not enabled and automatic setup is disabled."]);
            }

            try
            {
                var databaseName = await ScalarStringAsync(connection, "SELECT DB_NAME();", cancellationToken)
                    ?? throw new InvalidOperationException("Could not resolve the SQL Server database name.");
                await ExecuteAsync(connection,
                    $"ALTER DATABASE {Quote(databaseName)} SET CHANGE_TRACKING = ON (CHANGE_RETENTION = 7 DAYS, AUTO_CLEANUP = ON);",
                    cancellationToken);
                databaseEnabled = true;
            }
            catch (Exception ex)
            {
                errors.Add($"Failed to enable Change Tracking on database: {ex.Message}");
                return SetupResult(false, entityTypes, [], [], entityTypes, errors);
            }
        }

        foreach (var entityType in entityTypes)
        {
            var mapping = Registry.GetMapping(entityType);
            if (mapping is null)
            {
                failed.Add(entityType);
                errors.Add($"No Change Tracking mapping found for entity type '{entityType}'.");
                continue;
            }

            try
            {
                if (await IsTableChangeTrackingEnabledAsync(connection, mapping, cancellationToken))
                {
                    alreadyEnabled.Add(entityType);
                    continue;
                }

                await ExecuteAsync(connection,
                    $"ALTER TABLE {Quote(mapping.Schema)}.{Quote(mapping.Table)} ENABLE CHANGE_TRACKING WITH (TRACK_COLUMNS_UPDATED = ON);",
                    cancellationToken);
                enabledNow.Add(entityType);
            }
            catch (Exception ex)
            {
                failed.Add(entityType);
                errors.Add($"Failed to enable Change Tracking for {mapping.Schema}.{mapping.Table}: {ex.Message}");
            }
        }

        return SetupResult(failed.Count == 0, entityTypes, alreadyEnabled, enabledNow, failed, errors,
            databaseEnabled);
    }

    public override async Task<IReadOnlyCollection<CDCChangeRecord>> GetPendingChangesAsync(
        string entityType,
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        var mapping = Registry.GetMapping(entityType);
        if (mapping is null)
        {
            return [];
        }

        await EnsureReadyAsync(entityType, cancellationToken);
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var lastVersion = await LoadVersionAsync(connection, entityType, cancellationToken);
        var table = $"{Quote(mapping.Schema)}.{Quote(mapping.Table)}";
        var sql = $@"
SELECT TOP (@BatchSize) *
FROM CHANGETABLE(CHANGES {table}, @LastVersion) AS ct
ORDER BY SYS_CHANGE_VERSION ASC;";

        var pending = new List<(long EntityId, long Version, CDCOperation Operation)>();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = Math.Max(1, batchSize) });
        command.Parameters.Add(new SqlParameter("@LastVersion", SqlDbType.BigInt) { Value = lastVersion });

        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                var entityId = ReadInt64(reader, mapping.PrimaryKey);
                var version = Convert.ToInt64(reader["SYS_CHANGE_VERSION"], CultureInfo.InvariantCulture);
                var operation = reader["SYS_CHANGE_OPERATION"]?.ToString()?.ToLowerInvariant() switch
                {
                    "i" => CDCOperation.Insert,
                    "u" => CDCOperation.UpdateAfter,
                    "d" => CDCOperation.Delete,
                    _ => (CDCOperation?)null
                };

                if (!operation.HasValue)
                {
                    continue;
                }

                pending.Add((entityId, version, operation.Value));
            }
        }

        var changes = new List<CDCChangeRecord>(pending.Count);
        foreach (var change in pending)
        {
            var data = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                [mapping.PrimaryKey] = change.EntityId
            };

            if (change.Operation is CDCOperation.Insert or CDCOperation.UpdateAfter)
            {
                await LoadCurrentRowAsync(connection, mapping, change.EntityId, data, cancellationToken);
            }

            changes.Add(new CDCChangeRecord
            {
                EntityType = entityType,
                EntityId = change.EntityId,
                Operation = change.Operation,
                Lsn = EncodeVersion(change.Version),
                CapturedAt = DateTimeOffset.UtcNow,
                Data = data
            });
        }

        return changes;
    }

    public override async Task UpdateTrackingPositionAsync(
        string entityType,
        byte[] lastLsn,
        int processedCount,
        CancellationToken cancellationToken = default)
    {
        var version = DecodeVersion(lastLsn);
        lock (_stateLock)
        {
            _versions[entityType] = version;
        }

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await EnsureTrackingTableAsync(connection, cancellationToken);

        const string sql = @"
UPDATE Corevia.CDCTrackingPosition
SET LastLsn = @LastLsn,
    ProcessedCount = ProcessedCount + @ProcessedCount,
    LastProcessedAt = SYSUTCDATETIME()
WHERE EntityType = @EntityType;
IF @@ROWCOUNT = 0
BEGIN
    INSERT INTO Corevia.CDCTrackingPosition (EntityType, LastLsn, ProcessedCount, LastProcessedAt)
    VALUES (@EntityType, @LastLsn, @ProcessedCount, SYSUTCDATETIME());
END;";

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@EntityType", SqlDbType.NVarChar, 128) { Value = entityType });
        command.Parameters.Add(new SqlParameter("@LastLsn", SqlDbType.Binary, 10) { Value = EncodeVersion(version) });
        command.Parameters.Add(new SqlParameter("@ProcessedCount", SqlDbType.Int) { Value = processedCount });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task EnsureReadyAsync(string entityType, CancellationToken cancellationToken)
    {
        lock (_stateLock)
        {
            if (_readyEntities.Contains(entityType)) return;
        }

        var result = await EnsureCDCEnabledAsync([entityType], cancellationToken);
        if (!result.Success)
        {
            _logger.LogError("Change Tracking setup failed for {EntityType}: {Errors}",
                entityType, string.Join(" | ", result.Errors));
            return;
        }

        lock (_stateLock) _readyEntities.Add(entityType);
    }

    private async Task<long> LoadVersionAsync(SqlConnection connection, string entityType, CancellationToken cancellationToken)
    {
        lock (_stateLock)
        {
            if (_versions.TryGetValue(entityType, out var cachedVersion)) return cachedVersion;
        }

        await EnsureTrackingTableAsync(connection, cancellationToken);
        const string sql = "SELECT LastLsn FROM Corevia.CDCTrackingPosition WHERE EntityType = @EntityType;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@EntityType", SqlDbType.NVarChar, 128) { Value = entityType });
        var value = await command.ExecuteScalarAsync(cancellationToken);
        var loadedVersion = value is byte[] bytes ? DecodeVersion(bytes) : 0L;
        lock (_stateLock) _versions[entityType] = loadedVersion;
        return loadedVersion;
    }

    private static async Task LoadCurrentRowAsync(
        SqlConnection connection,
        CDCEntityMapping mapping,
        long entityId,
        Dictionary<string, object?> data,
        CancellationToken cancellationToken)
    {
        var sql = $"SELECT TOP 1 * FROM {Quote(mapping.Schema)}.{Quote(mapping.Table)} WHERE {Quote(mapping.PrimaryKey)} = @EntityId;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@EntityId", SqlDbType.BigInt) { Value = entityId });
        await using var row = await command.ExecuteReaderAsync(cancellationToken);
        if (!await row.ReadAsync(cancellationToken)) return;

        for (var index = 0; index < row.FieldCount; index++)
        {
            data[row.GetName(index)] = row.IsDBNull(index) ? null : row.GetValue(index);
        }
    }

    private static async Task<bool> IsChangeTrackingEnabledAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = "SELECT COUNT(*) FROM sys.change_tracking_databases WHERE database_id = DB_ID();";
        var value = await new SqlCommand(sql, connection).ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(value, CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<bool> IsTableChangeTrackingEnabledAsync(
        SqlConnection connection,
        CDCEntityMapping mapping,
        CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT COUNT(*)
FROM sys.change_tracking_tables ct
INNER JOIN sys.tables t ON t.object_id = ct.object_id
INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE s.name = @Schema AND t.name = @Table;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Schema", SqlDbType.NVarChar, 128) { Value = mapping.Schema });
        command.Parameters.Add(new SqlParameter("@Table", SqlDbType.NVarChar, 128) { Value = mapping.Table });
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0;
    }

    private static async Task EnsureTrackingTableAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = @"
IF SCHEMA_ID(N'Corevia') IS NULL EXEC(N'CREATE SCHEMA Corevia');
IF OBJECT_ID(N'Corevia.CDCTrackingPosition', N'U') IS NULL
BEGIN
    CREATE TABLE Corevia.CDCTrackingPosition
    (
        EntityType nvarchar(128) NOT NULL,
        LastLsn binary(10) NOT NULL,
        ProcessedCount bigint NOT NULL CONSTRAINT DF_CDCTrackingPosition_ProcessedCount DEFAULT (0),
        LastProcessedAt datetime2(7) NULL,
        CONSTRAINT PK_CDCTrackingPosition PRIMARY KEY (EntityType)
    );
END;";
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<string?> ScalarStringAsync(SqlConnection connection, string sql, CancellationToken cancellationToken)
        => (await new SqlCommand(sql, connection).ExecuteScalarAsync(cancellationToken))?.ToString();

    private static long ReadInt64(SqlDataReader reader, string column)
        => Convert.ToInt64(reader[column], CultureInfo.InvariantCulture);

    private static byte[] EncodeVersion(long version)
    {
        var bytes = new byte[10];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, version);
        return bytes;
    }

    private static long DecodeVersion(byte[] bytes)
        => bytes.Length >= 8 ? BinaryPrimitives.ReadInt64LittleEndian(bytes) : 0L;

    private static string Quote(string value)
        => $"[{value.Replace("]", "]]", StringComparison.Ordinal)}]";

    private static CDCSetupResult SetupResult(
        bool success,
        IReadOnlyCollection<string> requested,
        IReadOnlyCollection<string> alreadyEnabled,
        IReadOnlyCollection<string> enabledNow,
        IReadOnlyCollection<string> failed,
        IReadOnlyCollection<string> errors,
        bool databaseEnabled = true)
        => new()
        {
            Success = success,
            Message = success ? "SQL Server Change Tracking setup completed." : "SQL Server Change Tracking setup failed.",
            DatabaseCDCWasEnabled = databaseEnabled,
            DatabaseCDCEnabledNow = databaseEnabled,
            TablesAlreadyEnabled = [.. alreadyEnabled],
            TablesEnabledNow = [.. enabledNow],
            TablesFailed = [.. failed],
            Errors = [.. errors]
        };

    private static string BuildConnectionString(IConfiguration configuration)
    {
        var host = configuration["SQLSERVER_HOST"] ?? "sqlserver";
        var port = configuration["SQLSERVER_PORT"] ?? "1433";
        var user = configuration["SQLSERVER_USER"];
        var password = configuration["SQLSERVER_PASSWORD"];
        var database = configuration["SQLSERVER_DB"] ?? "Sepidar01";
        return SqlServerConnectionStringFactory.Build(host, port, database, user, password);
    }
}
