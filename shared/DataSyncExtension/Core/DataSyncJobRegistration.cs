namespace DataSyncExtension.Core;

internal sealed class DataSyncJobRegistration
{
    public DataSyncJobRegistration(Type jobType)
    {
        JobType = jobType ?? throw new ArgumentNullException(nameof(jobType));
    }

    public Type JobType { get; }
}
