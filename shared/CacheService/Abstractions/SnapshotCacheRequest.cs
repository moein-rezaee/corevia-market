using System;
using System.Threading;
using System.Threading.Tasks;

namespace CacheExtension.Abstractions;

public sealed class SnapshotCacheRequest<T>
{
    public required string PrimaryKey { get; init; }
    public required string SnapshotKey { get; init; }
    public required TimeSpan PrimaryTtl { get; init; }
    public required TimeSpan SnapshotTtl { get; init; }
    public required Func<CancellationToken, Task<T>> Fetch { get; init; }
    public string ResourceName { get; init; } = "cache entry";
}
