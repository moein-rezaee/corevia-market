namespace DidarSyncService.Application.Contracts;

public interface IProductSnapshotSyncRunner
{
    Task<ProductSyncRunResult> RunOnceAsync(string source, CancellationToken cancellationToken = default);
}
