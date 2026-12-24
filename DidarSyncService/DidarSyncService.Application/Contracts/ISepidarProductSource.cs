using DidarSyncService.Domain.Ports;

namespace DidarSyncService.Application.Contracts;

public interface ISepidarProductSource
{
    Task<IReadOnlyList<DidarProductSyncInput>> FetchAllProductsForSnapshotAsync(
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<DidarProductSyncInput> Products, int TotalCount)> FetchProductBatchAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<DidarProductSyncInput?> FetchProductByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);
}
