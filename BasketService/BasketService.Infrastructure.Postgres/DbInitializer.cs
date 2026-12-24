using BasketService.Domain.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace BasketService.Infrastructure.Postgres;

/// <summary>
/// Database initializer - ensures database and tables exist on startup
/// </summary>
public sealed class DbInitializer : IDbInitializer
{
    private readonly BasketDbContext _dbContext;
    private readonly ILogger<DbInitializer> _logger;

    public DbInitializer(BasketDbContext dbContext, ILogger<DbInitializer> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Initializing database...");

            var connectionString = _dbContext.Database.GetConnectionString();
            if (string.IsNullOrEmpty(connectionString))
            {
                _logger.LogError("Database connection string is empty or null.");
                throw new InvalidOperationException("Database connection string is not configured.");
            }

            // Parse connection string to get database name
            var connBuilder = new NpgsqlConnectionStringBuilder(connectionString);
            var databaseName = connBuilder.Database;

            // First, check if we can connect to the database
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);

            if (!canConnect)
            {
                _logger.LogWarning("Cannot connect to database '{DatabaseName}'. Attempting to create it...", databaseName);

                // Connect to postgres database to create our database
                connBuilder.Database = "postgres";

                await using var masterConnection = new NpgsqlConnection(connBuilder.ToString());
                await masterConnection.OpenAsync(cancellationToken);

                // Check if database exists
                await using var checkCommand = new NpgsqlCommand(
                    "SELECT 1 FROM pg_database WHERE datname = @dbName",
                    masterConnection);
                checkCommand.Parameters.AddWithValue("dbName", databaseName);

                var exists = await checkCommand.ExecuteScalarAsync(cancellationToken);

                if (exists == null)
                {
                    // Create database
                    _logger.LogInformation("Creating database '{DatabaseName}'...", databaseName);

                    // Database names cannot be parameterized, but we validate it comes from our configuration
                    await using var createCommand = new NpgsqlCommand(
                        $"CREATE DATABASE \"{databaseName}\"",
                        masterConnection);
                    await createCommand.ExecuteNonQueryAsync(cancellationToken);

                    _logger.LogInformation("Database '{DatabaseName}' created successfully.", databaseName);
                }
                else
                {
                    _logger.LogInformation("Database '{DatabaseName}' already exists.", databaseName);
                }
            }

            // EnsureCreated creates schema if not exists
            // Note: For production with migrations, use Migrate() instead
            var created = await _dbContext.Database.EnsureCreatedAsync(cancellationToken);

            if (created)
            {
                _logger.LogInformation("Database schema created successfully");
            }
            else
            {
                _logger.LogInformation("Database schema already exists");
            }

            await MergeDuplicateBasketItemsAsync(cancellationToken);
            await EnsureBasketItemUniqueIndexAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initializing database");
            throw;
        }
    }

    private async Task MergeDuplicateBasketItemsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
WITH ranked AS (
    SELECT
        "Id",
        "BasketId",
        "ItemId",
        "SaleTypeId",
        "UnitId",
        SUM("Quantity") OVER (
            PARTITION BY
                "BasketId",
                "ItemId",
                COALESCE("SaleTypeId", '00000000-0000-0000-0000-000000000000'::uuid),
                COALESCE("UnitId", '00000000-0000-0000-0000-000000000000'::uuid)
        ) AS total_quantity,
        ROW_NUMBER() OVER (
            PARTITION BY
                "BasketId",
                "ItemId",
                COALESCE("SaleTypeId", '00000000-0000-0000-0000-000000000000'::uuid),
                COALESCE("UnitId", '00000000-0000-0000-0000-000000000000'::uuid)
            ORDER BY "Id"
        ) AS rn
    FROM "BasketItems"
),
updated AS (
    UPDATE "BasketItems" b
    SET
        "Quantity" = r.total_quantity,
        "NetPrice" = CASE
            WHEN b."UnitPrice" IS NULL THEN NULL
            ELSE b."UnitPrice" * r.total_quantity
        END
    FROM ranked r
    WHERE b."Id" = r."Id" AND r.rn = 1
    RETURNING b."Id"
)
DELETE FROM "BasketItems" b
USING ranked r
WHERE b."Id" = r."Id" AND r.rn > 1;
""";

        await _dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        _logger.LogInformation("Duplicate basket item rows were merged (if any existed).");
    }

    private async Task EnsureBasketItemUniqueIndexAsync(CancellationToken cancellationToken)
    {
        const string sql = """
CREATE UNIQUE INDEX IF NOT EXISTS "UX_BasketItems_Basket_Item_SaleType_Unit"
ON "BasketItems"
(
    "BasketId",
    "ItemId",
    COALESCE("SaleTypeId", '00000000-0000-0000-0000-000000000000'::uuid),
    COALESCE("UnitId", '00000000-0000-0000-0000-000000000000'::uuid)
);
""";

        await _dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        _logger.LogInformation("Basket unique index is ensured.");
    }
}
