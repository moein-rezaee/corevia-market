using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.Outbox;

/// <summary>A pending product-change notification waiting in the outbox.</summary>
internal sealed record PendingProductChange(string ProductCode, Guid EventId, string Kind, DateTime LastEnqueuedAtUtc, int Attempts);

/// <summary>
/// Durable outbox for product-change events, stored in the shared CoreviaShared database (never in the customer's
/// accounting database). A Change Tracking handler only has to write here - a fast local insert - and a separate
/// publisher delivers to the broker with retry, so a broker outage, a slow consumer or a restart can no longer
/// lose an event after the Change Tracking position has moved on. One row per product (changes to the same
/// product coalesce); a row is removed only after the broker accepted it.
/// </summary>
internal sealed class ProductChangeOutbox
{
	public const string ChangedKind = "Changed";

	private static readonly SemaphoreSlim EnsureGate = new(1, 1);
	private static volatile bool _ready;

	private readonly string _connectionString;
	private readonly ILogger<ProductChangeOutbox> _logger;

	public ProductChangeOutbox(IConfiguration configuration, ILogger<ProductChangeOutbox> logger)
	{
		_logger = logger;
		Enabled = bool.TryParse(configuration["CT:Outbox:Enabled"], out var enabled) && enabled;
		_connectionString = BuildConnectionString(configuration);
	}

	public bool Enabled { get; }

	internal static string BuildConnectionString(IConfiguration configuration)
	{
		var host = configuration["COREVIA_SHARED_SQLSERVER_HOST"] ?? configuration["SQLSERVER_HOST"] ?? "localhost";
		var port = configuration["COREVIA_SHARED_SQLSERVER_PORT"] ?? configuration["SQLSERVER_PORT"] ?? "1433";
		var user = configuration["COREVIA_SHARED_SQLSERVER_USER"];
		var password = configuration["COREVIA_SHARED_SQLSERVER_PASSWORD"];
		var database = configuration["COREVIA_SHARED_SQLSERVER_DB"] ?? "CoreviaShared";
		var builder = new SqlConnectionStringBuilder
		{
			DataSource = string.IsNullOrWhiteSpace(port) ? host : $"{host},{port}",
			InitialCatalog = database,
			TrustServerCertificate = true,
			ConnectTimeout = 10
		};
		if (!string.IsNullOrWhiteSpace(user))
		{
			builder.UserID = user;
			builder.Password = password ?? string.Empty;
		}
		else
		{
			builder.IntegratedSecurity = true;
		}

		return builder.ConnectionString;
	}

	public async Task EnsureReadyAsync(CancellationToken cancellationToken)
	{
		if (_ready) return;
		await EnsureGate.WaitAsync(cancellationToken).ConfigureAwait(false);
		try
		{
			if (_ready) return;
			var builder = new SqlConnectionStringBuilder(_connectionString);
			var databaseName = builder.InitialCatalog;
			builder.InitialCatalog = "master";
			await using (var master = new SqlConnection(builder.ConnectionString))
			{
				await master.OpenAsync(cancellationToken).ConfigureAwait(false);
				await using var check = new SqlCommand("SELECT COUNT(1) FROM sys.databases WHERE name = @name;", master);
				check.Parameters.AddWithValue("@name", databaseName);
				if (Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0) == 0)
				{
					_logger.LogInformation("Creating SQL Server database '{DatabaseName}'.", databaseName);
					var safe = databaseName.Replace("]", "]]", StringComparison.Ordinal);
					await using var create = new SqlCommand($"CREATE DATABASE [{safe}];", master);
					await create.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
					await using var recovery = new SqlCommand($"ALTER DATABASE [{safe}] SET RECOVERY SIMPLE;", master);
					await recovery.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
				}
			}

			await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
			await using var ddl = new SqlCommand("""
				IF SCHEMA_ID(N'CatalogOutbox') IS NULL
					EXEC(N'CREATE SCHEMA CatalogOutbox');

				IF OBJECT_ID(N'CatalogOutbox.ProductChange', N'U') IS NULL
				BEGIN
					CREATE TABLE CatalogOutbox.ProductChange
					(
						ProductCode nvarchar(100) NOT NULL,
						EventId uniqueidentifier NOT NULL,
						Kind nvarchar(20) NOT NULL,
						FirstEnqueuedAt datetime2(7) NOT NULL,
						LastEnqueuedAt datetime2(7) NOT NULL,
						Attempts int NOT NULL CONSTRAINT DF_CatalogOutbox_ProductChange_Attempts DEFAULT 0,
						NextAttemptAt datetime2(7) NOT NULL,
						LastError nvarchar(400) NULL,
						CONSTRAINT PK_CatalogOutbox_ProductChange PRIMARY KEY (ProductCode)
					);
				END;

				IF OBJECT_ID(N'CatalogOutbox.PollState', N'U') IS NULL
				BEGIN
					CREATE TABLE CatalogOutbox.PollState
					(
						EntityType nvarchar(100) NOT NULL,
						LastPollAt datetime2(7) NOT NULL,
						CONSTRAINT PK_CatalogOutbox_PollState PRIMARY KEY (EntityType)
					);
				END;
				""", connection);
			await ddl.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
			_ready = true;
		}
		finally
		{
			EnsureGate.Release();
		}
	}

	/// <summary>Records that these products changed. Throws if the outbox cannot be written, so the caller does not move its position on.</summary>
	public async Task EnqueueAsync(IEnumerable<string> productCodes, string kind, CancellationToken cancellationToken)
	{
		var codes = productCodes.Where(code => !string.IsNullOrWhiteSpace(code)).Select(code => code.Trim()).Distinct(StringComparer.Ordinal).ToArray();
		if (codes.Length == 0) return;

		await EnsureReadyAsync(cancellationToken).ConfigureAwait(false);
		await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
		await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
		foreach (var code in codes)
		{
			await using var command = new SqlCommand("""
				MERGE CatalogOutbox.ProductChange WITH (HOLDLOCK) AS target
				USING (SELECT @code AS ProductCode) AS source ON target.ProductCode = source.ProductCode
				WHEN MATCHED THEN
					UPDATE SET LastEnqueuedAt = SYSUTCDATETIME(), NextAttemptAt = SYSUTCDATETIME(), Kind = @kind
				WHEN NOT MATCHED THEN
					INSERT (ProductCode, EventId, Kind, FirstEnqueuedAt, LastEnqueuedAt, Attempts, NextAttemptAt)
					VALUES (@code, NEWID(), @kind, SYSUTCDATETIME(), SYSUTCDATETIME(), 0, SYSUTCDATETIME());
				""", connection, transaction);
			command.Parameters.AddWithValue("@code", code);
			command.Parameters.AddWithValue("@kind", kind);
			await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
		}

		await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
	}

	public async Task<IReadOnlyList<PendingProductChange>> GetDueAsync(int max, CancellationToken cancellationToken)
	{
		await EnsureReadyAsync(cancellationToken).ConfigureAwait(false);
		await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
		await using var command = new SqlCommand("""
			SELECT TOP (@max) ProductCode, EventId, Kind, LastEnqueuedAt, Attempts
			FROM CatalogOutbox.ProductChange
			WHERE NextAttemptAt <= SYSUTCDATETIME()
			ORDER BY FirstEnqueuedAt;
			""", connection);
		command.Parameters.AddWithValue("@max", max);
		var result = new List<PendingProductChange>();
		await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
		while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
		{
			result.Add(new PendingProductChange(
				reader.GetString(0), reader.GetGuid(1), reader.GetString(2), reader.GetDateTime(3), reader.GetInt32(4)));
		}

		return result;
	}

	/// <summary>Removes the row only if nothing newer arrived for the product while it was being published.</summary>
	public async Task CompleteAsync(PendingProductChange item, CancellationToken cancellationToken)
	{
		await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
		await using var command = new SqlCommand(
			"DELETE FROM CatalogOutbox.ProductChange WHERE ProductCode = @code AND LastEnqueuedAt = @seen;", connection);
		command.Parameters.AddWithValue("@code", item.ProductCode);
		command.Parameters.Add(new SqlParameter("@seen", System.Data.SqlDbType.DateTime2) { Value = item.LastEnqueuedAtUtc, Scale = 7 });
		await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
	}

	public async Task FailAsync(PendingProductChange item, string error, CancellationToken cancellationToken)
	{
		var delaySeconds = (int)Math.Min(300, Math.Pow(2, Math.Min(item.Attempts + 1, 8)));
		await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
		await using var command = new SqlCommand("""
			UPDATE CatalogOutbox.ProductChange
			SET Attempts = Attempts + 1, NextAttemptAt = DATEADD(second, @delay, SYSUTCDATETIME()), LastError = @error
			WHERE ProductCode = @code;
			""", connection);
		command.Parameters.AddWithValue("@delay", delaySeconds);
		command.Parameters.AddWithValue("@error", error.Length > 400 ? error[..400] : error);
		command.Parameters.AddWithValue("@code", item.ProductCode);
		await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
	}

	public async Task<DateTime?> GetLastPollAsync(string entityType, CancellationToken cancellationToken)
	{
		await EnsureReadyAsync(cancellationToken).ConfigureAwait(false);
		await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
		await using var command = new SqlCommand("SELECT LastPollAt FROM CatalogOutbox.PollState WHERE EntityType = @type;", connection);
		command.Parameters.AddWithValue("@type", entityType);
		var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
		return value is DateTime dateTime ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc) : null;
	}

	public async Task SaveLastPollAsync(string entityType, CancellationToken cancellationToken)
	{
		await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
		await using var command = new SqlCommand("""
			MERGE CatalogOutbox.PollState WITH (HOLDLOCK) AS target
			USING (SELECT @type AS EntityType) AS source ON target.EntityType = source.EntityType
			WHEN MATCHED THEN UPDATE SET LastPollAt = SYSUTCDATETIME()
			WHEN NOT MATCHED THEN INSERT (EntityType, LastPollAt) VALUES (@type, SYSUTCDATETIME());
			""", connection);
		command.Parameters.AddWithValue("@type", entityType);
		await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
	}

	public async Task<long> CountPendingAsync(CancellationToken cancellationToken)
	{
		await EnsureReadyAsync(cancellationToken).ConfigureAwait(false);
		await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
		await using var command = new SqlCommand("SELECT COUNT_BIG(1) FROM CatalogOutbox.ProductChange;", connection);
		return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0L);
	}

	private async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken)
	{
		var connection = new SqlConnection(_connectionString);
		await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
		return connection;
	}
}
