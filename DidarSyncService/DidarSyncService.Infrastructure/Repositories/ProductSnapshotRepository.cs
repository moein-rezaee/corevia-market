using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DidarSyncService.Infrastructure.Repositories;

internal sealed class ProductSnapshotRepository(DidarSyncDbContext context) : IProductSnapshotRepository
{
    private const int MaxSnapshotVersionAttempts = 5;
    private readonly DidarSyncDbContext _context = context;

    public async Task<int> GetNextVersionAsync(string provider, CancellationToken cancellationToken = default)
    {
        var maxVersion = await _context.ProductSnapshots
            .AsNoTracking()
            .Where(s => s.Provider == provider)
            .Select(s => (int?)s.Version)
            .MaxAsync(cancellationToken);

        return (maxVersion ?? 0) + 1;
    }

    public Task<ProductSnapshot?> GetActiveAsync(string provider, CancellationToken cancellationToken = default)
    {
        return _context.ProductSnapshots
            .AsNoTracking()
            .Where(s => s.Provider == provider && s.IsActive && s.Status == ProductSnapshotStatus.Completed)
            .OrderByDescending(s => s.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ProductSnapshot> AddBuildingSnapshotAsync(string provider, CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; attempt <= MaxSnapshotVersionAttempts; attempt++)
        {
            var snapshot = new ProductSnapshot
            {
                Provider = provider,
                Version = await GetNextVersionAsync(provider, cancellationToken),
                Status = ProductSnapshotStatus.Building,
                StartedAt = DateTimeOffset.UtcNow
            };

            _context.ProductSnapshots.Add(snapshot);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return snapshot;
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex) && attempt < MaxSnapshotVersionAttempts)
            {
                _context.Entry(snapshot).State = EntityState.Detached;
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), cancellationToken);
            }
        }

        throw new InvalidOperationException($"Could not allocate a unique product snapshot version for provider '{provider}'.");
    }

    public async Task<ProductSnapshot> AddAsync(ProductSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        _context.ProductSnapshots.Add(snapshot);
        await _context.SaveChangesAsync(cancellationToken);
        return snapshot;
    }

    public async Task<ProductSnapshot> UpdateAsync(ProductSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        DetachTracked(snapshot.Id);
        _context.ProductSnapshots.Update(snapshot);
        await _context.SaveChangesAsync(cancellationToken);
        return snapshot;
    }

    public async Task ArchiveActiveSnapshotsExceptAsync(string provider, Guid activeSnapshotId, CancellationToken cancellationToken = default)
    {
        var snapshots = await _context.ProductSnapshots
            .Where(s => s.Provider == provider && s.IsActive && s.Id != activeSnapshotId)
            .ToListAsync(cancellationToken);

        foreach (var snapshot in snapshots)
        {
            _context.Entry(snapshot).State = EntityState.Detached;
            _context.ProductSnapshots.Update(snapshot with
            {
                Status = ProductSnapshotStatus.Archived,
                IsActive = false,
                CompletedAt = snapshot.CompletedAt ?? DateTimeOffset.UtcNow
            });
        }

        if (snapshots.Count > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    private void DetachTracked(Guid id)
    {
        var tracked = _context.ChangeTracker.Entries<ProductSnapshot>().FirstOrDefault(e => e.Entity.Id == id);
        if (tracked is not null)
        {
            tracked.State = EntityState.Detached;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException switch
        {
            PostgresException postgresException => postgresException.SqlState == PostgresErrorCodes.UniqueViolation,
            SqlException sqlException => sqlException.Number is 2601 or 2627,
            _ => false
        };
    }
}
