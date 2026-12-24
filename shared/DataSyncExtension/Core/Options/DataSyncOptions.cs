namespace DataSyncExtension.Core.Options;

public class DataSyncOptions
{
    public IDictionary<string, DataSyncJobOptions> Jobs { get; set; } = new Dictionary<string, DataSyncJobOptions>(StringComparer.OrdinalIgnoreCase);
}
