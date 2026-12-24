using System;
using System.Threading;
using System.Threading.Tasks;

namespace CacheExtension.Abstractions;

public interface ICacheSnapshotService
{
    Task<T> GetOrFetchAsync<T>(SnapshotCacheRequest<T> request, CancellationToken cancellationToken = default);
    Task<T> RefreshAsync<T>(SnapshotCacheRequest<T> request, CancellationToken cancellationToken = default);
}
