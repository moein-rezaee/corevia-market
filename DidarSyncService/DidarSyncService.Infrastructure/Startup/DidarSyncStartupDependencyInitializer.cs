using DidarSyncService.Infrastructure.Data;
using DidarSyncService.Infrastructure.Resilience;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DidarSyncService.Infrastructure.Startup;

public sealed class DidarSyncStartupDependencyInitializer(
    DidarSyncDbInitializer dbInitializer,
    IConfiguration configuration,
    ILogger<DidarSyncStartupDependencyInitializer> logger)
{
    private readonly DidarSyncDbInitializer _dbInitializer = dbInitializer;
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<DidarSyncStartupDependencyInitializer> _logger = logger;

    public async Task WaitUntilReadyAsync(CancellationToken cancellationToken = default)
    {
        var retryDelaySeconds = Math.Max(_configuration.GetValue<int?>("DidarSync:Startup:RetryDelaySeconds") ?? 10, 1);
        var attempt = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            attempt++;

            try
            {
                await _dbInitializer.InitializeAsync(cancellationToken).ConfigureAwait(false);
                _logger.LogInformation("DidarSync startup dependencies are ready");
                return;
            }
            catch (Exception ex) when (DatabaseConnectivityGuard.IsDatabaseUnavailable(ex))
            {
                _logger.LogWarning(
                    ex,
                    "DidarSync database is unavailable on startup attempt {Attempt}. Retrying in {DelaySeconds}s",
                    attempt,
                    retryDelaySeconds);
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "DidarSync startup failed due to non-recoverable database initialization error");
                throw new InvalidOperationException(
                    "DidarSync service startup aborted: non-recoverable database initialization error.",
                    ex);
            }

            await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds), cancellationToken).ConfigureAwait(false);
        }

        throw new OperationCanceledException("DidarSync startup dependency initialization was canceled.", cancellationToken);
    }
}
