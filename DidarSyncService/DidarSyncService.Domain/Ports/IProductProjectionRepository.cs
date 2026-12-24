using DidarSyncService.Domain.Entities;

namespace DidarSyncService.Domain.Ports;

public interface IProductProjectionRepository
{
    Task AddRangeAsync(IReadOnlyCollection<ProductProjection> projections, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductProjection>> GetActivePageAsync(
        string provider,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ProductProjection?> GetActiveByCodeAsync(
        string provider,
        string code,
        CancellationToken cancellationToken = default);

    Task<int> SoftDeleteBySnapshotAsync(Guid snapshotId, CancellationToken cancellationToken = default);
}
