using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SqlServerConnection;

namespace DidarSyncService.Infrastructure.Data;

public sealed class DidarSyncDbInitializer(
    DidarSyncDbContext dbContext,
    IConfiguration configuration,
    ILogger<DidarSyncDbInitializer> logger)
{
    private readonly DidarSyncDbContext _dbContext = dbContext;
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<DidarSyncDbInitializer> _logger = logger;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Initializing DidarSync database");

        if (_dbContext.Database.IsSqlServer())
        {
            await EnsureSqlServerDatabaseExistsAsync(cancellationToken).ConfigureAwait(false);
            await _dbContext.Database.ExecuteSqlRawAsync(
                "ALTER DATABASE CURRENT SET RECOVERY SIMPLE WITH NO_WAIT;",
                cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("DidarSync SQL Server database recovery model is SIMPLE to allow transaction-log reuse");
        }

        var pendingMigrations = await _dbContext.Database.GetPendingMigrationsAsync(cancellationToken)
            .ConfigureAwait(false);

        if (pendingMigrations.Any())
        {
            _logger.LogWarning(
                "Detected {Count} pending DidarSync migrations. Attempting to apply them before startup continues.",
                pendingMigrations.Count());

            await _dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Applied pending DidarSync migrations successfully");
            return;
        }

        await _dbContext.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("DidarSync database schema is ready");
    }

    private async Task EnsureSqlServerDatabaseExistsAsync(CancellationToken cancellationToken)
    {
        var host = _configuration["SQLSERVER_HOST"] ?? "localhost";
        var port = _configuration["SQLSERVER_PORT"] ?? "1433";
        var user = _configuration["SQLSERVER_USER"];
        var password = _configuration["SQLSERVER_PASSWORD"] ?? _configuration["MSSQL_SA_PASSWORD"];
        var database = _configuration["SQLSERVER_DB"] ?? "didarsyncdb";

        var masterConnectionString =
            SqlServerConnectionStringFactory.Build(host, port, "master", user, password);

        await using var connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var checkCommand = new SqlCommand(
            "SELECT COUNT(1) FROM sys.databases WHERE name = @dbName;",
            connection);
        checkCommand.Parameters.AddWithValue("@dbName", database);
        var exists = (int)(await checkCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0);
        if (exists > 0)
        {
            return;
        }

        _logger.LogInformation("Creating SQL Server database {Database}", database);
        var safeDatabaseName = database.Replace("]", "]]", StringComparison.Ordinal);
        await using var createCommand = new SqlCommand(
            $"CREATE DATABASE [{safeDatabaseName}];",
            connection);
        await createCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
