using DidarSyncService.Domain.Entities;

namespace DidarSyncService.Application.Contracts;

public interface IProductSnapshotBuilder
{
    Task<ProductSnapshot> BuildSnapshotAsync(CancellationToken cancellationToken = default);
}
