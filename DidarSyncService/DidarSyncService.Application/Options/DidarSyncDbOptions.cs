namespace DidarSyncService.Application.Options;

public sealed class DidarSyncDbOptions
{
    public const string SectionName = "DidarSyncDb";

    public string Provider { get; set; } = "Postgres";
    public int CommandTimeoutSeconds { get; set; } = 30;
}
