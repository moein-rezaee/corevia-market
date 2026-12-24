namespace CatalogService.Infrastructure.SepidarDB.Resilience;

public sealed class SepidarDbRetryOptions
{
	public int RetryDelaySeconds { get; set; } = 5;
	public int LogEveryAttempts { get; set; } = 5;
}
