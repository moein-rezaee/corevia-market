using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CatalogService.Infrastructure.SepidarDB.Resilience;

internal sealed class SepidarDbRetryPolicy(
    IOptions<SepidarDbRetryOptions> options,
    ILogger<SepidarDbRetryPolicy> logger) : ISepidarDbRetryPolicy
{
	private readonly SepidarDbRetryOptions _options = options.Value;
	private readonly ILogger<SepidarDbRetryPolicy> _logger = logger;

	public async Task ExecuteAsync(
	    Func<CancellationToken, Task> action,
	    string operationName,
	    CancellationToken cancellationToken)
	{
		await ExecuteInternalAsync(async token =>
		{
			await action(token).ConfigureAwait(false);
			return true;
		}, operationName, cancellationToken).ConfigureAwait(false);
	}

	public async Task<T> ExecuteAsync<T>(
	    Func<CancellationToken, Task<T>> action,
	    string operationName,
	    CancellationToken cancellationToken)
	{
		return await ExecuteInternalAsync(action, operationName, cancellationToken).ConfigureAwait(false);
	}

	private async Task<T> ExecuteInternalAsync<T>(
	    Func<CancellationToken, Task<T>> action,
	    string operationName,
	    CancellationToken cancellationToken)
	{
		var delaySeconds = Math.Max(_options.RetryDelaySeconds, 1);
		var attempt = 0;

		while (!cancellationToken.IsCancellationRequested)
		{
			attempt++;

			try
			{
				return await action(cancellationToken).ConfigureAwait(false);
			}
			catch (Exception ex) when (DatabaseConnectivityGuard.IsDatabaseUnavailable(ex))
			{
				if (attempt == 1 || attempt % _options.LogEveryAttempts == 0)
				{
					_logger.LogWarning(
					    ex,
					    "SepidarDB is unavailable for {Operation}. Attempt {Attempt}. Retrying in {DelaySeconds}s",
					    operationName,
					    attempt,
					    delaySeconds);
				}

				await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken).ConfigureAwait(false);
			}
		}

		throw new OperationCanceledException(
		    $"SepidarDB retry loop canceled for operation '{operationName}'.",
		    cancellationToken);
	}
}
