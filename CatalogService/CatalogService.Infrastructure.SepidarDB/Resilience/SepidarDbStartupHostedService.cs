using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SepidarDB.Resilience;

internal sealed class SepidarDbStartupHostedService(
   IConfiguration configuration,
   SepidarDbConnectionGuard connectionGuard,
   ILogger<SepidarDbStartupHostedService> logger) : IHostedService
{
	private readonly IConfiguration _configuration = configuration;
	private readonly SepidarDbConnectionGuard _connectionGuard = connectionGuard;
	private readonly ILogger<SepidarDbStartupHostedService> _logger = logger;

	public async Task StartAsync(CancellationToken cancellationToken)
	{
		var provider = _configuration["ServiceProvider:DefaultProvider"] ?? "SepidarRest";
		if (!provider.Equals("SepidarDB", StringComparison.OrdinalIgnoreCase))
		{
			_logger.LogInformation(
			    "SepidarDB startup wait skipped (provider: {Provider}).",
			    provider);
			return;
		}

		_logger.LogInformation("Waiting for SepidarDB to become available...");
		await _connectionGuard.WaitUntilReadyAsync(cancellationToken).ConfigureAwait(false);
	}

	public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
