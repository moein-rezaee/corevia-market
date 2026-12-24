using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using CacheExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CacheExtension.Core;

internal sealed class CacheSnapshotService : ICacheSnapshotService
{
    private static class InFlightFetches<T>
    {
        public static readonly ConcurrentDictionary<string, Lazy<Task<T>>> ByCacheKey = new(StringComparer.Ordinal);
    }

    private readonly ICacheService _cacheService;
    private readonly ILogger<CacheSnapshotService> _logger;

    public CacheSnapshotService(ICacheService cacheService, ILogger<CacheSnapshotService> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<T> GetOrFetchAsync<T>(SnapshotCacheRequest<T> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var cached = await _cacheService.GetAsync<T>(request.PrimaryKey, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            return cached;
        }

        try
        {
            return await FetchOnceAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            var snapshot = await _cacheService.GetAsync<T>(request.SnapshotKey, cancellationToken).ConfigureAwait(false);
            if (snapshot is not null)
            {
                _logger.LogWarning(ex, "Serving snapshot for {Resource} from {SnapshotKey}", request.ResourceName, request.SnapshotKey);
                await _cacheService.SetAsync(request.PrimaryKey, snapshot, request.PrimaryTtl, cancellationToken).ConfigureAwait(false);
                return snapshot;
            }

            _logger.LogWarning(ex, "Snapshot cache for {Resource} is empty; propagating failure.", request.ResourceName);
            throw;
        }
    }

    public async Task<T> RefreshAsync<T>(SnapshotCacheRequest<T> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            return await FetchOnceAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Snapshot refresh failed for {Resource}. Keeping previous values.", request.ResourceName);
            throw;
        }
    }

    private async Task<T> FetchAndPersistAsync<T>(SnapshotCacheRequest<T> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request.Fetch);

        var data = await request.Fetch(cancellationToken).ConfigureAwait(false);
        await PersistAsync(request, data, cancellationToken).ConfigureAwait(false);
        return data;
    }

    private async Task<T> FetchOnceAsync<T>(
        SnapshotCacheRequest<T> request,
        CancellationToken cancellationToken)
    {
        var fetchKey = request.PrimaryKey;
        var candidate = new Lazy<Task<T>>(
            () => FetchAndPersistAsync(request, CancellationToken.None),
            LazyThreadSafetyMode.ExecutionAndPublication);
        var shared = InFlightFetches<T>.ByCacheKey.GetOrAdd(fetchKey, candidate);

        if (!ReferenceEquals(candidate, shared))
        {
            _logger.LogDebug("Joining in-flight cache fetch for {Resource}", request.ResourceName);
        }

        var fetchTask = shared.Value;
        _ = fetchTask.ContinueWith(
            _ => InFlightFetches<T>.ByCacheKey.TryRemove(
                new KeyValuePair<string, Lazy<Task<T>>>(fetchKey, shared)),
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        return await fetchTask.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private Task PersistAsync<T>(SnapshotCacheRequest<T> request, T value, CancellationToken cancellationToken)
    {
        var snapshotTtl = request.SnapshotTtl >= request.PrimaryTtl
            ? request.SnapshotTtl
            : request.PrimaryTtl;

        return Task.WhenAll(
            _cacheService.SetAsync(request.PrimaryKey, value, request.PrimaryTtl, cancellationToken),
            _cacheService.SetAsync(request.SnapshotKey, value, snapshotTtl, cancellationToken));
    }
}
