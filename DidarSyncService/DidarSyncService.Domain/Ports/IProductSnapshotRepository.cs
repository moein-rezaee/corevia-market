using DidarSyncService.Domain.Entities;

namespace DidarSyncService.Domain.Ports;

public interface IProductSnapshotRepository
{
    Task<int> GetNextVersionAsync(string provider, CancellationToken cancellationToken = default);
    Task<ProductSnapshot?> GetActiveAsync(string provider, CancellationToken cancellationToken = default);
    Task<ProductSnapshot> AddBuildingSnapshotAsync(string provider, CancellationToken cancellationToken = default);
    Task<ProductSnapshot> AddAsync(ProductSnapshot snapshot, CancellationToken cancellationToken = default);
    Task<ProductSnapshot> UpdateAsync(ProductSnapshot snapshot, CancellationToken cancellationToken = default);
    Task ArchiveActiveSnapshotsExceptAsync(string provider, Guid activeSnapshotId, CancellationToken cancellationToken = default);
}
