namespace DataSyncExtension.Abstractions;

public interface IDataSyncJob
{
    string Name { get; }
    TimeSpan DefaultInterval { get; }
    Task ExecuteAsync(CancellationToken cancellationToken);
}
