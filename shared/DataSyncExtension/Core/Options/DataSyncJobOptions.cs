namespace DataSyncExtension.Core.Options;

public class DataSyncJobOptions
{
    public bool Enabled { get; set; } = true;
    public int IntervalSeconds { get; set; } = 300;
    public bool RunOnStartup { get; set; } = true;

    public TimeSpan GetInterval(TimeSpan defaultInterval)
    {
        if (IntervalSeconds <= 0)
        {
            return defaultInterval;
        }

        return TimeSpan.FromSeconds(IntervalSeconds);
    }
}
