using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.SepidarDB.Models;

namespace OrderService.Infrastructure.SepidarDB.Outbox;

/// <summary>
/// Shared write path into the separate outbox database, used by both the
/// fast path (SepidarDbOrderRepository, right after the quotation commits)
/// and the reconciliation safety net
/// (WooQuotationOutboxReconciliationHostedService). Both callers can race
/// for the same quotation; TryInsertAsync makes that race safe by relying on
/// QuotationRef's primary key instead of a lock or a pre-check, so a losing
/// writer just sees "already there" rather than a duplicate row. See
/// docs/specs/woo-quotation-receipt-flow.md, Stage 5.
/// </summary>
internal sealed class QuotationEventOutboxStore(
	QuotationEventOutboxDbContext context,
	ILogger<QuotationEventOutboxStore> logger)
{
	private static volatile bool _databaseEnsured;

	/// <summary>
	/// Creates the CoreviaShared database itself when it does not exist yet,
	/// using the same login as the outbox connection against "master" (mirrors
	/// IdentityService's database bootstrap). Idempotent and cached per process.
	/// </summary>
	public async Task EnsureDatabaseAsync(CancellationToken cancellationToken)
	{
		if (_databaseEnsured)
		{
			return;
		}

		var connectionString = context.Database.GetConnectionString();
		if (string.IsNullOrWhiteSpace(connectionString))
		{
			throw new InvalidOperationException("CoreviaShared SQL Server connection string is not configured.");
		}

		var builder = new SqlConnectionStringBuilder(connectionString);
		var databaseName = builder.InitialCatalog;
		if (string.IsNullOrWhiteSpace(databaseName))
		{
			throw new InvalidOperationException("CoreviaShared database name is missing from the connection string.");
		}

		builder.InitialCatalog = "master";
		await using var master = new SqlConnection(builder.ConnectionString);
		await master.OpenAsync(cancellationToken).ConfigureAwait(false);

		await using (var check = new SqlCommand("SELECT COUNT(1) FROM sys.databases WHERE name = @dbName;", master))
		{
			check.Parameters.AddWithValue("@dbName", databaseName);
			var exists = Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
			if (exists == 0)
			{
				logger.LogInformation("Creating SQL Server database '{DatabaseName}'.", databaseName);
				var safeName = databaseName.Replace("]", "]]", StringComparison.Ordinal);
				await using var create = new SqlCommand($"CREATE DATABASE [{safeName}];", master);
				await create.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
				// Small, self-truncating log: this database only holds a transient outbox.
				await using var recovery = new SqlCommand($"ALTER DATABASE [{safeName}] SET RECOVERY SIMPLE;", master);
				await recovery.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
			}
		}

		_databaseEnsured = true;
	}

	public async Task EnsureTableAsync(CancellationToken cancellationToken)
	{
		await EnsureDatabaseAsync(cancellationToken).ConfigureAwait(false);

		await context.Database.ExecuteSqlRawAsync("""
			IF SCHEMA_ID(N'WooOutbox') IS NULL
				EXEC(N'CREATE SCHEMA WooOutbox');

			IF OBJECT_ID(N'WooOutbox.QuotationEventOutbox', N'U') IS NULL
			BEGIN
				CREATE TABLE WooOutbox.QuotationEventOutbox
				(
					QuotationRef int NOT NULL,
					EventId uniqueidentifier NOT NULL,
					OrderNumber int NULL,
					CustomerBusinessId nvarchar(200) NULL,
					Description nvarchar(255) NULL,
					TotalAmount decimal(19, 4) NOT NULL,
					QuotationDate datetime NOT NULL,
					CreatedAt datetime NOT NULL,
					Attempts int NOT NULL DEFAULT 0,
					PublishedAt datetime NULL,
					CONSTRAINT PK_WooOutbox_QuotationEventOutbox PRIMARY KEY (QuotationRef),
					CONSTRAINT UQ_WooOutbox_QuotationEventOutbox_EventId UNIQUE (EventId)
				);
			END;

			IF COL_LENGTH(N'WooOutbox.QuotationEventOutbox', N'PublishedAt') IS NULL
				ALTER TABLE WooOutbox.QuotationEventOutbox ADD PublishedAt datetime NULL;
			""", cancellationToken).ConfigureAwait(false);
	}

	/// <summary>
	/// Returns true if this call inserted the row, false if a row for this
	/// QuotationRef already existed (the normal, expected outcome of a race
	/// between the fast path and the reconciliation pass - not an error).
	/// </summary>
	public async Task<bool> TryInsertAsync(QuotationEventOutboxEntity entity, CancellationToken cancellationToken)
	{
		context.QuotationEventOutbox.Add(entity);
		try
		{
			await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			return true;
		}
		catch (DbUpdateException)
		{
			context.Entry(entity).State = EntityState.Detached;
			logger.LogDebug(
				"Quotation event outbox row already present, treating as already recorded. QuotationRef={QuotationRef}",
				entity.QuotationRef);
			return false;
		}
	}
}
