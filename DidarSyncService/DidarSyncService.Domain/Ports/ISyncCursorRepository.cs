using DidarSyncService.Domain.Entities;

namespace DidarSyncService.Domain.Ports;

public interface ISyncCursorRepository
{
    Task<SyncCursor?> GetAsync(string name, CancellationToken cancellationToken = default);
    Task<SyncCursor> UpsertAsync(SyncCursor cursor, CancellationToken cancellationToken = default);
}
