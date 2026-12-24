using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SqlServerConnection;

namespace CatalogService.Infrastructure.SepidarDB.Resilience;

internal sealed class SepidarDbConnectionGuard(
    IConfiguration configuration,
    ISepidarDbRetryPolicy retryPolicy,
    ILogger<SepidarDbConnectionGuard> logger)
{
	private readonly IConfiguration _configuration = configuration;
	private readonly ISepidarDbRetryPolicy _retryPolicy = retryPolicy;
	private readonly ILogger<SepidarDbConnectionGuard> _logger = logger;

	public async Task WaitUntilReadyAsync(CancellationToken cancellationToken = default)
	{
		var connectionString = BuildConnectionString();
		await _retryPolicy.ExecuteAsync(
		    async token =>
		    {
			    await using var connection = new SqlConnection(connectionString);
			    await connection.OpenAsync(token).ConfigureAwait(false);
			    await using var command = connection.CreateCommand();
			    command.CommandText = "SELECT 1";
			    command.CommandTimeout = 5;
			    await command.ExecuteScalarAsync(token).ConfigureAwait(false);
		    },
		    "StartupConnectivity",
		    cancellationToken).ConfigureAwait(false);

		_logger.LogInformation("SepidarDB startup connectivity check passed.");
	}

	private string BuildConnectionString()
	{
		var host = _configuration["SQLSERVER_HOST"] ?? "localhost";
		var port = _configuration["SQLSERVER_PORT"] ?? "1433";
		var user = _configuration["SQLSERVER_USER"];
		var password = _configuration["SQLSERVER_PASSWORD"];
		var database = _configuration["SQLSERVER_DB"] ?? "Sepidar01";

		return SqlServerConnectionStringFactory.Build(host, port, database, user, password);
	}
}
