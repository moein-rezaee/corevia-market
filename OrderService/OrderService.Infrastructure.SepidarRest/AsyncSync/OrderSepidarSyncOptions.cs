namespace OrderService.Infrastructure.SepidarRest.AsyncSync;

internal sealed class OrderSepidarSyncOptions
{
    public const string SectionName = "Order:SepidarSync";

    public bool Enabled { get; set; } = true;
    public int CacheTtlMinutes { get; set; } = 1440;
    public int MaxAttempts { get; set; } = 6;
    public int RetryDelaySeconds { get; set; } = 10;

    public TimeSpan CacheTtl => TimeSpan.FromMinutes(Math.Max(CacheTtlMinutes, 1));
    public TimeSpan RetryDelay => TimeSpan.FromSeconds(Math.Max(RetryDelaySeconds, 1));
}

