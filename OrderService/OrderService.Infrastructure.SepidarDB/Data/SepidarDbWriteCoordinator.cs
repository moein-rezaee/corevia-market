using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using System.Data;

namespace OrderService.Infrastructure.SepidarDB.Data;

internal sealed class SepidarDbWriteCoordinator(
    SepidarDbContext context,
    IOptions<SepidarDbOptions> options)
{
    private readonly SepidarDbContext _context = context;
    private readonly SepidarDbCounterSyncOptions _options = options.Value.CounterSync;

    public async Task AcquireWriteLockAsync(string resource, CancellationToken cancellationToken)
    {
        var timeoutMs = Math.Max(_options.AppLockTimeoutSeconds, 1) * 1000;
        await _context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @lockResult int;
            EXEC @lockResult = sp_getapplock
                @Resource = {resource},
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = {timeoutMs};
            IF @lockResult < 0
                THROW 51000, 'Could not acquire Sepidar direct-write lock.', 1;
            """, cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> GetNextIdAsync(string tableName, string fieldName, CancellationToken cancellationToken)
    {
        Exception? firstException = null;

        foreach (var candidateTableName in GetTableNameCandidates(tableName))
        {
            try
            {
                return await ExecuteGetNextIdAsync(candidateTableName, fieldName, cancellationToken).ConfigureAwait(false);
            }
            catch (SqlException ex) when (candidateTableName != tableName)
            {
                firstException ??= ex;
            }
            catch (InvalidOperationException ex) when (candidateTableName != tableName)
            {
                firstException ??= ex;
            }
            catch (SqlException ex) when (tableName.Contains('.', StringComparison.Ordinal))
            {
                firstException ??= ex;
            }
            catch (InvalidOperationException ex) when (tableName.Contains('.', StringComparison.Ordinal))
            {
                firstException ??= ex;
            }
        }

        throw firstException ?? new InvalidOperationException($"Sepidar GetNextId failed for {tableName}.{fieldName}.");
    }

    private async Task<int> ExecuteGetNextIdAsync(string tableName, string fieldName, CancellationToken cancellationToken)
    {
        var connection = _context.Database.GetDbConnection();
        var shouldCloseConnection = connection.State != ConnectionState.Open;

        if (shouldCloseConnection)
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = "EXEC FMK.spGetNextId @TableName, @NextId OUTPUT, @IncValue";

            var tableParameter = command.CreateParameter();
            tableParameter.ParameterName = "@TableName";
            tableParameter.Value = tableName;
            command.Parameters.Add(tableParameter);

            var nextIdParameter = command.CreateParameter();
            nextIdParameter.ParameterName = "@NextId";
            nextIdParameter.DbType = DbType.Int32;
            nextIdParameter.Direction = ParameterDirection.Output;
            command.Parameters.Add(nextIdParameter);

            var incrementParameter = command.CreateParameter();
            incrementParameter.ParameterName = "@IncValue";
            incrementParameter.DbType = DbType.Int32;
            incrementParameter.Value = 1;
            command.Parameters.Add(incrementParameter);

            object? result = null;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false) && !reader.IsDBNull(0))
                {
                    result = reader.GetValue(0);
                }
            }

            result ??= nextIdParameter.Value is null or DBNull ? null : nextIdParameter.Value;
            if (result is null)
            {
                throw new InvalidOperationException($"Sepidar GetNextId did not return a value for {tableName}.{fieldName}.");
            }

            return Convert.ToInt32(result);
        }
        finally
        {
            if (shouldCloseConnection)
            {
                await connection.CloseAsync().ConfigureAwait(false);
            }
        }
    }

    private static IEnumerable<string> GetTableNameCandidates(string tableName)
    {
        yield return tableName;

        var dotIndex = tableName.IndexOf('.', StringComparison.Ordinal);
        if (dotIndex >= 0 && dotIndex < tableName.Length - 1)
        {
            yield return tableName[(dotIndex + 1)..];
        }
    }

    public async Task SyncQuotationAsync(int quotationId, int number, CancellationToken cancellationToken)
    {
        await SyncIdentitySeedAsync("SLS", "Quotation", quotationId, cancellationToken).ConfigureAwait(false);
        await ExecuteConfiguredStatementsAsync(
            "SLS.Quotation",
            _options.QuotationStatements,
            quotationId,
            number,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task SyncQuotationItemAsync(int quotationItemId, CancellationToken cancellationToken)
    {
        await SyncIdentitySeedAsync("SLS", "QuotationItem", quotationItemId, cancellationToken).ConfigureAwait(false);
        await ExecuteConfiguredStatementsAsync(
            "SLS.QuotationItem",
            _options.QuotationItemStatements,
            quotationItemId,
            number: null,
            cancellationToken).ConfigureAwait(false);
    }

    public Task SyncQuotationCommissionBrokerAsync(int quotationCommissionBrokerId, CancellationToken cancellationToken) =>
        SyncIdentitySeedAsync("SLS", "QuotationCommissionBroker", quotationCommissionBrokerId, cancellationToken);

    private async Task SyncIdentitySeedAsync(string schema, string table, int id, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        await _context.Database.ExecuteSqlRawAsync("""
            IF OBJECTPROPERTY(OBJECT_ID(QUOTENAME(@SchemaName) + N'.' + QUOTENAME(@TableName)), 'TableHasIdentity') = 1
            BEGIN
                DECLARE @qualifiedName nvarchar(300) = QUOTENAME(@SchemaName) + N'.' + QUOTENAME(@TableName);
                DECLARE @sql nvarchar(max) = N'DBCC CHECKIDENT (''' + REPLACE(@qualifiedName, '''', '''''') + N''', RESEED, ' + CONVERT(nvarchar(20), @Id) + N') WITH NO_INFOMSGS';
                EXEC (@sql);
            END
            """, [
                new SqlParameter("@SchemaName", schema),
                new SqlParameter("@TableName", table),
                new SqlParameter("@Id", id)
            ], cancellationToken).ConfigureAwait(false);
    }

    private async Task ExecuteConfiguredStatementsAsync(
        string entityName,
        IReadOnlyCollection<string> statements,
        int id,
        int? number,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        var executableStatements = statements
            .Where(statement => !string.IsNullOrWhiteSpace(statement))
            .ToArray();

        if (executableStatements.Length == 0)
        {
            if (_options.RequireConfiguredStatements)
            {
                throw new InvalidOperationException(
                    $"Sepidar counter synchronization SQL is required for {entityName} but no statements are configured.");
            }

            return;
        }

        foreach (var statement in executableStatements)
        {
            await _context.Database.ExecuteSqlRawAsync(
                statement,
                [
                    new SqlParameter("@Id", id),
                    new SqlParameter("@Number", (object?)number ?? DBNull.Value)
                ],
                cancellationToken).ConfigureAwait(false);
        }
    }
}
