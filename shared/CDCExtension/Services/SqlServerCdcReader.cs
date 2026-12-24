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

public sealed class SqlServerCdcReader(
    CDCEntityMappingRegistry registry,
    IOptions<CDCOptions> options,
    IConfiguration configuration,
    ILogger<SqlServerCdcReader> logger) : BaseCDCReader(registry, options, logger)
{
	private static readonly byte[] ZeroLsn = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

	private readonly ILogger<SqlServerCdcReader> _logger = logger;
	private readonly string _connectionString = BuildConnectionString(configuration);
	private readonly Dictionary<string, byte[]> _lastLsnByEntity = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, string> _captureInstanceByEntity = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _cdcReadyEntities = new(StringComparer.OrdinalIgnoreCase);
	private readonly Lock _lsnLock = new();
	private readonly Lock _captureBootstrapLock = new();
	private DateTimeOffset? _lastCaptureBootstrapAttemptUtc;

	public override async Task<bool> CheckCDCEnabledAsync(CancellationToken cancellationToken = default)
	{
		await using var connection = new SqlConnection(_connectionString);
		await connection.OpenAsync(cancellationToken);

		await using var command = new SqlCommand("SELECT is_cdc_enabled FROM sys.databases WHERE name = DB_NAME();", connection);
		var result = await command.ExecuteScalarAsync(cancellationToken);
		return Convert.ToInt32(result, CultureInfo.InvariantCulture) == 1;
	}

	public override async Task<CDCSetupResult> EnsureCDCEnabledAsync(IEnumerable<string> enabledEntityTypes, CancellationToken cancellationToken = default)
	{
		var entityTypes = enabledEntityTypes.ToList();
		var tablesAlreadyEnabled = new List<string>();
		var tablesEnabledNow = new List<string>();
		var tablesFailed = new List<string>();
		var errors = new List<string>();

		await using var connection = new SqlConnection(_connectionString);
		await connection.OpenAsync(cancellationToken);

		var dbCdcWasEnabled = await IsDatabaseCdcEnabledAsync(connection, cancellationToken);
		var dbCdcEnabledNow = dbCdcWasEnabled;

		await EnsureCaptureInfrastructureActiveAsync(connection, forceManualCapture: false, cancellationToken);

		if (!dbCdcWasEnabled)
		{
			try
			{
				await EnsureDatabaseOwnerPrincipalAsync(connection, cancellationToken);
				await ExecuteNonQueryAsync(connection, "EXEC sys.sp_cdc_enable_db;", cancellationToken);
				dbCdcEnabledNow = true;
			}
			catch (Exception ex)
			{
				errors.Add($"Failed to enable CDC on database: {ex.Message}");
				return new CDCSetupResult
				{
					Success = false,
					Message = "Failed to enable CDC on database.",
					DatabaseCDCWasEnabled = false,
					DatabaseCDCEnabledNow = false,
					TablesAlreadyEnabled = [],
					TablesEnabledNow = [],
					TablesFailed = entityTypes,
					Errors = errors
				};
			}
		}

		foreach (var entityType in entityTypes)
		{
			var mapping = Registry.GetMapping(entityType);
			if (mapping is null)
			{
				tablesFailed.Add(entityType);
				errors.Add($"No CDC mapping found for entity type '{entityType}'.");
				continue;
			}

			var isTableEnabled = await IsTableCdcEnabledAsync(connection, mapping.Schema, mapping.Table, cancellationToken);
			if (isTableEnabled)
			{
				tablesAlreadyEnabled.Add(entityType);
				continue;
			}

			try
			{
				var sql = $@"
EXEC sys.sp_cdc_enable_table
     @source_schema = N'{mapping.Schema}',
     @source_name = N'{mapping.Table}',
     @role_name = NULL,
     @capture_instance = N'{mapping.CaptureInstance}',
     @supports_net_changes = 0;";
				await ExecuteNonQueryAsync(connection, sql, cancellationToken);
				tablesEnabledNow.Add(entityType);
			}
			catch (Exception ex)
			{
				tablesFailed.Add(entityType);
				errors.Add($"Failed to enable CDC for {mapping.Schema}.{mapping.Table}: {ex.Message}");
			}
		}

		var success = tablesFailed.Count == 0;
		return new CDCSetupResult
		{
			Success = success,
			Message = success ? "CDC setup completed." : "CDC setup completed with errors.",
			DatabaseCDCWasEnabled = dbCdcWasEnabled,
			DatabaseCDCEnabledNow = dbCdcEnabledNow,
			TablesAlreadyEnabled = tablesAlreadyEnabled,
			TablesEnabledNow = tablesEnabledNow,
			TablesFailed = tablesFailed,
			Errors = errors
		};
	}

	public override async Task<IReadOnlyCollection<CDCChangeRecord>> GetPendingChangesAsync(string entityType, int batchSize, CancellationToken cancellationToken = default)
	{
		var mapping = Registry.GetMapping(entityType);
		if (mapping is null)
		{
			return [];
		}

		await EnsureCdcReadyForEntityAsync(entityType, cancellationToken);

		await using var connection = new SqlConnection(_connectionString);
		await connection.OpenAsync(cancellationToken);

		await EnsureCaptureInfrastructureActiveAsync(connection, forceManualCapture: true, cancellationToken);
		await EnsureTrackingTableAsync(connection, cancellationToken);

		var lastLsn = await LoadLastLsnAsync(connection, entityType, cancellationToken);
		var captureInstance = await ResolveCaptureInstanceAsync(connection, entityType, mapping, cancellationToken);
		if (string.IsNullOrWhiteSpace(captureInstance))
		{
			return [];
		}

		var ctTable = $"cdc.[{captureInstance}_CT]";
		var sql = $@"
SELECT TOP (@BatchSize) *
FROM {ctTable}
WHERE __$start_lsn > @LastLsn
        ORDER BY __$start_lsn ASC, __$seqval ASC;";

		var changes = new List<CDCChangeRecord>();

		await using var command = new SqlCommand(sql, connection);
		command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize });
		command.Parameters.Add(new SqlParameter("@LastLsn", SqlDbType.Binary, 10) { Value = lastLsn });

		try
		{
			await using var reader = await command.ExecuteReaderAsync(cancellationToken);
			while (await reader.ReadAsync(cancellationToken))
			{
				var lsn = (byte[])reader["__$start_lsn"];
				var operation = Convert.ToInt32(reader["__$operation"], CultureInfo.InvariantCulture);
				var data = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

				for (var i = 0; i < reader.FieldCount; i++)
				{
					var name = reader.GetName(i);
					if (name.StartsWith("__$", StringComparison.Ordinal))
					{
						continue;
					}

					data[name] = reader.IsDBNull(i) ? null : reader.GetValue(i);
				}

				if (!TryGetEntityId(data, mapping.PrimaryKey, out var entityId))
				{
					continue;
				}

				var mappedOperation = MapOperation(operation);
				if (mappedOperation is null)
				{
					continue;
				}

				changes.Add(new CDCChangeRecord
				{
					EntityType = entityType,
					EntityId = entityId,
					Operation = mappedOperation.Value,
					Lsn = lsn,
					CapturedAt = DateTimeOffset.UtcNow,
					Data = data
				});
			}
		}
		catch (SqlException ex) when (ex.Number == 208)
		{
			_logger.LogWarning(ex, "CDC capture table not found for entity type {EntityType}.", entityType);
			return [];
		}

		return changes;
	}

	public override async Task UpdateTrackingPositionAsync(string entityType, byte[] lastLsn, int processedCount, CancellationToken cancellationToken = default)
	{
		lock (_lsnLock)
		{
			_lastLsnByEntity[entityType] = lastLsn.ToArray();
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
    INSERT INTO Corevia.CDCTrackingPosition
        (EntityType, LastLsn, ProcessedCount, LastProcessedAt)
    VALUES
        (@EntityType, @LastLsn, @ProcessedCount, SYSUTCDATETIME());
END;";

		await using var command = new SqlCommand(sql, connection);
		command.Parameters.Add(new SqlParameter("@EntityType", SqlDbType.NVarChar, 128) { Value = entityType });
		command.Parameters.Add(new SqlParameter("@LastLsn", SqlDbType.Binary, 10) { Value = lastLsn });
		command.Parameters.Add(new SqlParameter("@ProcessedCount", SqlDbType.Int) { Value = processedCount });
		await command.ExecuteNonQueryAsync(cancellationToken);
	}

	private static string BuildConnectionString(IConfiguration configuration)
	{
		var host = configuration["SQLSERVER_HOST"] ?? "sqlserver";
		var port = configuration["SQLSERVER_PORT"] ?? "1433";
		var user = configuration["SQLSERVER_USER"];
		var password = configuration["SQLSERVER_PASSWORD"];
		var database = configuration["SQLSERVER_DB"] ?? "Sepidar01";

		return SqlServerConnectionStringFactory.Build(host, port, database, user, password);
	}

	private static async Task<bool> IsDatabaseCdcEnabledAsync(SqlConnection connection, CancellationToken cancellationToken)
	{
		await using var cmd = new SqlCommand("SELECT is_cdc_enabled FROM sys.databases WHERE name = DB_NAME();", connection);
		var value = await cmd.ExecuteScalarAsync(cancellationToken);
		return Convert.ToInt32(value, CultureInfo.InvariantCulture) == 1;
	}

	private static async Task<bool> IsTableCdcEnabledAsync(SqlConnection connection, string schema, string table, CancellationToken cancellationToken)
	{
		const string sql = @"
SELECT COUNT(*)
FROM cdc.change_tables ct
INNER JOIN sys.tables t ON t.object_id = ct.source_object_id
INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE s.name = @Schema AND t.name = @Table;";

		await using var cmd = new SqlCommand(sql, connection);
		cmd.Parameters.AddWithValue("@Schema", schema);
		cmd.Parameters.AddWithValue("@Table", table);
		var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
		return count > 0;
	}

	private async Task EnsureDatabaseOwnerPrincipalAsync(SqlConnection connection, CancellationToken cancellationToken)
	{
		const string sql = @"
SELECT
    DB_NAME() AS DatabaseName,
    ORIGINAL_LOGIN() AS CurrentLogin,
    SUSER_SNAME(d.owner_sid) AS OwnerName,
    CONVERT(int, CASE WHEN dp.sid = d.owner_sid THEN 1 ELSE 0 END) AS DboMatchesOwner
FROM sys.databases d
INNER JOIN sys.database_principals dp ON dp.name = N'dbo'
WHERE d.database_id = DB_ID();";

		await using var cmd = new SqlCommand(sql, connection);
		await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

		if (!await reader.ReadAsync(cancellationToken))
		{
			throw new InvalidOperationException("Could not inspect SQL Server database owner metadata before enabling CDC.");
		}

		var databaseName = reader["DatabaseName"]?.ToString();
		var currentLogin = reader["CurrentLogin"]?.ToString();
		var ownerName = reader["OwnerName"]?.ToString();
		var dboMatchesOwner = Convert.ToInt32(reader["DboMatchesOwner"], CultureInfo.InvariantCulture) == 1;

		await reader.CloseAsync();

		if (string.IsNullOrWhiteSpace(databaseName))
		{
			throw new InvalidOperationException("Could not resolve current SQL Server database name before enabling CDC.");
		}

		if (dboMatchesOwner && !string.IsNullOrWhiteSpace(ownerName))
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(currentLogin))
		{
			throw new InvalidOperationException(
			    $"Database '{databaseName}' has an invalid dbo owner mapping and the current login could not be resolved.");
		}

		_logger.LogWarning(
		    "Database {DatabaseName} has an invalid dbo owner mapping or unresolved database owner {OwnerName}. Repairing ownership to current login {CurrentLogin} before enabling CDC.",
		    databaseName,
		    ownerName,
		    currentLogin);

		var repairSql = $"ALTER AUTHORIZATION ON DATABASE::{QuoteSqlIdentifier(databaseName)} TO {QuoteSqlIdentifier(currentLogin)};";
		await ExecuteNonQueryAsync(connection, repairSql, cancellationToken);
	}

	private static async Task ExecuteNonQueryAsync(SqlConnection connection, string sql, CancellationToken cancellationToken, int? commandTimeoutSeconds = null)
	{
		await using var cmd = new SqlCommand(sql, connection);
		if (commandTimeoutSeconds.HasValue)
		{
			cmd.CommandTimeout = commandTimeoutSeconds.Value;
		}

		await cmd.ExecuteNonQueryAsync(cancellationToken);
	}

	private static string QuoteSqlIdentifier(string value)
	    => $"[{value.Replace("]", "]]", StringComparison.Ordinal)}]";

	private async Task<byte[]> LoadLastLsnAsync(SqlConnection connection, string entityType, CancellationToken cancellationToken)
	{
		lock (_lsnLock)
		{
			if (_lastLsnByEntity.TryGetValue(entityType, out var lsn))
			{
				return lsn.ToArray();
			}
		}

		const string sql = "SELECT LastLsn FROM Corevia.CDCTrackingPosition WHERE EntityType = @EntityType;";
		await using var command = new SqlCommand(sql, connection);
		command.Parameters.Add(new SqlParameter("@EntityType", SqlDbType.NVarChar, 128) { Value = entityType });
		var value = await command.ExecuteScalarAsync(cancellationToken);
		var persisted = value is byte[] bytes && bytes.Length == 10 ? bytes : ZeroLsn;
		lock (_lsnLock)
		{
			_lastLsnByEntity[entityType] = persisted.ToArray();
		}
		return persisted;
	}

	private static async Task EnsureTrackingTableAsync(SqlConnection connection, CancellationToken cancellationToken)
	{
		const string sql = @"
IF SCHEMA_ID(N'Corevia') IS NULL
    EXEC(N'CREATE SCHEMA Corevia');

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

	private async Task<string?> ResolveCaptureInstanceAsync(
	    SqlConnection connection,
	    string entityType,
	    CDCEntityMapping mapping,
	    CancellationToken cancellationToken)
	{
		lock (_lsnLock)
		{
			if (_captureInstanceByEntity.TryGetValue(entityType, out var cached) && !string.IsNullOrWhiteSpace(cached))
			{
				return cached;
			}
		}

		const string sql = @"
SELECT TOP 1 ct.capture_instance
FROM cdc.change_tables ct
INNER JOIN sys.tables t ON t.object_id = ct.source_object_id
INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE s.name = @Schema AND t.name = @Table
ORDER BY ct.create_date DESC;";

		await using var cmd = new SqlCommand(sql, connection);
		cmd.Parameters.AddWithValue("@Schema", mapping.Schema);
		cmd.Parameters.AddWithValue("@Table", mapping.Table);
		var captureInstance = (await cmd.ExecuteScalarAsync(cancellationToken))?.ToString();

		if (string.IsNullOrWhiteSpace(captureInstance))
		{
			// Fallback to configured mapping if metadata query does not return a row.
			captureInstance = mapping.CaptureInstance;
		}

		if (string.IsNullOrWhiteSpace(captureInstance))
		{
			return null;
		}

		lock (_lsnLock)
		{
			_captureInstanceByEntity[entityType] = captureInstance;
		}

		return captureInstance;
	}

	private static bool TryGetEntityId(Dictionary<string, object?> data, string primaryKey, out long entityId)
	{
		entityId = 0;
		if (!data.TryGetValue(primaryKey, out var value) || value is null)
		{
			return false;
		}

		try
		{
			entityId = Convert.ToInt64(value, CultureInfo.InvariantCulture);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static CDCOperation? MapOperation(int operation)
	    => operation switch
	    {
		    2 => CDCOperation.Insert,
		    3 => CDCOperation.UpdateBefore,
		    4 => CDCOperation.UpdateAfter,
		    1 => CDCOperation.Delete,
		    _ => null
	    };

	private async Task EnsureCdcReadyForEntityAsync(string entityType, CancellationToken cancellationToken)
	{
		lock (_lsnLock)
		{
			if (_cdcReadyEntities.Contains(entityType))
			{
				return;
			}
		}

		try
		{
			var result = await EnsureCDCEnabledAsync([entityType], cancellationToken);
			if (!result.Success)
			{
				_logger.LogWarning("CDC ensure failed for {EntityType}: {Message}. Errors: {Errors}",
				    entityType, result.Message, string.Join(" | ", result.Errors));
				return;
			}

			lock (_lsnLock)
			{
				_cdcReadyEntities.Add(entityType);
			}
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Failed to ensure CDC readiness for {EntityType}", entityType);
		}
	}

	private async Task EnsureCaptureInfrastructureActiveAsync(SqlConnection connection, bool forceManualCapture, CancellationToken cancellationToken)
	{
		if (!Options.AutoEnableCDC)
		{
			return;
		}

		var shouldAttempt = false;
		lock (_captureBootstrapLock)
		{
			if (!_lastCaptureBootstrapAttemptUtc.HasValue || DateTimeOffset.UtcNow - _lastCaptureBootstrapAttemptUtc.Value > TimeSpan.FromMinutes(1))
			{
				_lastCaptureBootstrapAttemptUtc = DateTimeOffset.UtcNow;
				shouldAttempt = true;
			}
		}

		if (!shouldAttempt)
		{
			return;
		}

		try
		{
			var agentRunning = await IsSqlServerAgentRunningAsync(connection, cancellationToken);
			var captureJobStarted = await TryStartCaptureJobAsync(connection, cancellationToken);

			if (!captureJobStarted && !agentRunning)
			{
				var serviceStarted = await TryStartSqlServerAgentAsync(connection, cancellationToken);
				agentRunning = await IsSqlServerAgentRunningAsync(connection, cancellationToken);
				if (serviceStarted || agentRunning)
				{
					captureJobStarted = await TryStartCaptureJobAsync(connection, cancellationToken);
				}
			}

			if (!captureJobStarted && !agentRunning)
			{
				_logger.LogWarning("SQL Server Agent is not running and the CDC capture job could not be started. CDC capture may not advance automatically.");
			}

			if (forceManualCapture && !await HasRecentCdcScanSessionAsync(connection, cancellationToken))
			{
				await TryRunManualCaptureAsync(connection, cancellationToken);
			}
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Failed to ensure CDC capture infrastructure is active.");
		}
	}

	private static async Task<bool> IsSqlServerAgentRunningAsync(SqlConnection connection, CancellationToken cancellationToken)
	{
		const string sql = @"
SELECT TOP 1 status_desc
FROM sys.dm_server_services
WHERE servicename LIKE 'SQL Server Agent%';";

		try
		{
			await using var cmd = new SqlCommand(sql, connection);
			var status = (await cmd.ExecuteScalarAsync(cancellationToken))?.ToString();
			return string.Equals(status, "Running", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	private async Task<bool> TryStartSqlServerAgentAsync(SqlConnection connection, CancellationToken cancellationToken)
	{
		try
		{
			_logger.LogInformation("SQL Server Agent is not reported as running. Attempting service-control start as CDC capture fallback.");
			await ExecuteNonQueryAsync(connection, "EXEC master.dbo.xp_servicecontrol N'START', N'SQLServerAgent';", cancellationToken, 15);
			return true;
		}
		catch (Exception ex)
		{
			_logger.LogDebug(ex, "SQL Server Agent service-control start did not complete. CDC capture job/manual capture fallback will continue.");
			return false;
		}
	}

	private async Task<bool> TryStartCaptureJobAsync(SqlConnection connection, CancellationToken cancellationToken)
	{
		try
		{
			await ExecuteNonQueryAsync(connection, "EXEC sys.sp_cdc_start_job @job_type = N'capture';", cancellationToken, 15);
			return true;
		}
		catch (Exception ex)
		{
			if (IsBenignCdcCaptureJobStartException(ex))
			{
				_logger.LogDebug(ex, "SQL CDC capture job start returned a benign already-running/already-started response.");
				return true;
			}

			_logger.LogWarning(ex, "Could not start SQL CDC capture job automatically.");
			return false;
		}
	}

	private static bool IsBenignCdcCaptureJobStartException(Exception exception)
	{
		var message = exception.ToString();
		return message.Contains("already running", StringComparison.OrdinalIgnoreCase)
		       || message.Contains("already started", StringComparison.OrdinalIgnoreCase)
		       || message.Contains("is currently running", StringComparison.OrdinalIgnoreCase);
	}

	private static async Task<bool> HasRecentCdcScanSessionAsync(SqlConnection connection, CancellationToken cancellationToken)
	{
		const string sql = @"
SELECT TOP 1 COUNT(*)
FROM sys.dm_cdc_log_scan_sessions
WHERE session_id > 0
  AND (
        end_time IS NULL
        OR end_time >= DATEADD(MINUTE, -2, GETDATE())
        OR start_time >= DATEADD(MINUTE, -2, GETDATE())
      );";

		try
		{
			await using var cmd = new SqlCommand(sql, connection);
			var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
			return count > 0;
		}
		catch
		{
			return false;
		}
	}

	private async Task TryRunManualCaptureAsync(SqlConnection connection, CancellationToken cancellationToken)
	{
		try
		{
			_logger.LogWarning("No active or recent CDC scan session detected. Running manual CDC capture as a fallback.");
			await ExecuteNonQueryAsync(connection, "EXEC sys.sp_MScdc_capture_job;", cancellationToken, 45);
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Manual CDC capture fallback did not complete successfully.");
		}
	}
}
