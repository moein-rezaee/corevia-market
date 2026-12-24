using DataSyncExtension.Core.Options;

namespace DataSyncExtension.Core;

internal sealed class DataSyncJobSchedule
{
    public DataSyncJobSchedule(string jobName, Type jobType, DataSyncJobOptions options, TimeSpan defaultInterval)
    {
        JobName = jobName;
        JobType = jobType;
        Options = options;
        DefaultInterval = defaultInterval;
    }

    public string JobName { get; }
    public Type JobType { get; }
    public DataSyncJobOptions Options { get; }
    public TimeSpan DefaultInterval { get; }
    public TimeSpan Interval => Options.GetInterval(DefaultInterval);
    public SemaphoreSlim Gate { get; } = new(1, 1);
}
