using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DidarSyncService.Infrastructure.Repositories;

internal sealed class SyncOutboxRepository(DidarSyncDbContext context) : ISyncOutboxRepository
{
    private readonly DidarSyncDbContext _context = context;

    public async Task EnqueueAsync(SyncOutboxType type, string key, string source, DateTimeOffset nextAttemptAt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Outbox key cannot be empty.", nameof(key));
        }

        key = key.Trim();
        source = string.IsNullOrWhiteSpace(source) ? "Unknown" : source.Trim();

        var updated = await _context.SyncOutboxItems
            .Where(o => o.Type == type && o.Key == key && (o.Status != SyncOutboxStatus.Succeeded || o.Source != source))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.Status, SyncOutboxStatus.Pending)
                    .SetProperty(o => o.Source, source)
                    .SetProperty(o => o.NextAttemptAt, nextAttemptAt)
                    .SetProperty(o => o.LockedUntil, (DateTimeOffset?)null)
                    .SetProperty(o => o.LockOwner, (string?)null)
                    .SetProperty(o => o.CompletedAt, (DateTimeOffset?)null)
                    .SetProperty(o => o.LastErrorMessage, (string?)null)
                    .SetProperty(o => o.LastErrorStackTrace, (string?)null),
                cancellationToken);

        if (updated > 0 || await _context.SyncOutboxItems.AnyAsync(o => o.Type == type && o.Key == key && o.Status == SyncOutboxStatus.Succeeded && o.Source == source, cancellationToken))
        {
            return;
        }

        _context.SyncOutboxItems.Add(new SyncOutbox
        {
            Type = type,
            Key = key,
            Source = source,
            NextAttemptAt = nextAttemptAt
        });

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SyncOutbox>> GetPageAsync(int maxItems, SyncOutboxStatus? status = null, CancellationToken cancellationToken = default)
    {
        maxItems = Math.Clamp(maxItems, 1, 500);

        var query = _context.SyncOutboxItems.AsNoTracking();
        if (status is not null)
        {
            query = query.Where(o => o.Status == status);
        }

        return await query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.NextAttemptAt)
            .Take(maxItems)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SyncOutbox>> GetDueAsync(int maxItems, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        maxItems = Math.Clamp(maxItems, 1, 500);

        return await _context.SyncOutboxItems
            .AsNoTracking()
            .Where(o =>
                (o.Status == SyncOutboxStatus.Pending || o.Status == SyncOutboxStatus.Failed) &&
                o.NextAttemptAt <= now &&
                (o.LockedUntil == null || o.LockedUntil < now))
            .OrderBy(o => o.NextAttemptAt)
            .Take(maxItems)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryAcquireAsync(Guid id, string lockOwner, DateTimeOffset now, DateTimeOffset lockedUntil, CancellationToken cancellationToken = default)
    {
        var rows = await _context.SyncOutboxItems
            .Where(o => o.Id == id && (o.LockedUntil == null || o.LockedUntil < now) && o.Status != SyncOutboxStatus.Succeeded)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.Status, SyncOutboxStatus.Processing)
                    .SetProperty(o => o.LockOwner, lockOwner)
                    .SetProperty(o => o.LockedUntil, lockedUntil)
                    .SetProperty(o => o.LastAttemptAt, now),
                cancellationToken);

        return rows == 1;
    }

    public Task MarkSucceededAsync(Guid id, DateTimeOffset completedAt, CancellationToken cancellationToken = default)
    {
        return _context.SyncOutboxItems
            .Where(o => o.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.Status, SyncOutboxStatus.Succeeded)
                    .SetProperty(o => o.CompletedAt, completedAt)
                    .SetProperty(o => o.LockedUntil, (DateTimeOffset?)null)
                    .SetProperty(o => o.LockOwner, (string?)null),
                cancellationToken);
    }

    public Task MarkFailedAsync(Guid id, DateTimeOffset now, DateTimeOffset nextAttemptAt, string errorMessage, string? stackTrace, CancellationToken cancellationToken = default)
    {
        return _context.SyncOutboxItems
            .Where(o => o.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.Status, SyncOutboxStatus.Failed)
                    .SetProperty(o => o.Attempt, o => o.Attempt + 1)
                    .SetProperty(o => o.LastAttemptAt, now)
                    .SetProperty(o => o.NextAttemptAt, nextAttemptAt)
                    .SetProperty(o => o.LastErrorMessage, errorMessage)
                    .SetProperty(o => o.LastErrorStackTrace, stackTrace)
                    .SetProperty(o => o.LockedUntil, (DateTimeOffset?)null)
                    .SetProperty(o => o.LockOwner, (string?)null),
                cancellationToken);
    }

    public async Task<bool> RetryAsync(Guid id, DateTimeOffset nextAttemptAt, string source, CancellationToken cancellationToken = default)
    {
        source = string.IsNullOrWhiteSpace(source) ? "ManualRetry" : source.Trim();

        var rows = await _context.SyncOutboxItems
            .Where(o => o.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(o => o.Status, SyncOutboxStatus.Pending)
                    .SetProperty(o => o.Source, source)
                    .SetProperty(o => o.NextAttemptAt, nextAttemptAt)
                    .SetProperty(o => o.LockedUntil, (DateTimeOffset?)null)
                    .SetProperty(o => o.LockOwner, (string?)null)
                    .SetProperty(o => o.CompletedAt, (DateTimeOffset?)null)
                    .SetProperty(o => o.LastErrorMessage, (string?)null)
                    .SetProperty(o => o.LastErrorStackTrace, (string?)null),
                cancellationToken);

        return rows == 1;
    }
}
