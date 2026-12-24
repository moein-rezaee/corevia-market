using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DidarSyncService.Infrastructure.Repositories;

internal sealed class ProductProjectionRepository(DidarSyncDbContext context) : IProductProjectionRepository
{
    private readonly DidarSyncDbContext _context = context;

    public async Task AddRangeAsync(IReadOnlyCollection<ProductProjection> projections, CancellationToken cancellationToken = default)
    {
        if (projections.Count == 0)
        {
            return;
        }

        _context.ProductProjections.AddRange(projections);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductProjection>> GetActivePageAsync(
        string provider,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 500);

        return await _context.ProductProjections
            .AsNoTracking()
            .Join(
                _context.ProductSnapshots.AsNoTracking(),
                p => p.SnapshotId,
                s => s.Id,
                (Projection, Snapshot) => new { Projection, Snapshot })
            .Where(x =>
                x.Projection.Provider == provider &&
                !x.Projection.IsDeleted &&
                x.Snapshot.Provider == provider &&
                x.Snapshot.IsActive &&
                x.Snapshot.Status == ProductSnapshotStatus.Completed)
            .OrderBy(x => x.Projection.ProviderProductCode)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => x.Projection)
            .ToListAsync(cancellationToken);
    }

    public Task<ProductProjection?> GetActiveByCodeAsync(
        string provider,
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim();

        return _context.ProductProjections
            .AsNoTracking()
            .Join(
                _context.ProductSnapshots.AsNoTracking(),
                p => p.SnapshotId,
                s => s.Id,
                (Projection, Snapshot) => new { Projection, Snapshot })
            .Where(x =>
                x.Projection.Provider == provider &&
                x.Projection.ProviderProductCode == normalizedCode &&
                !x.Projection.IsDeleted &&
                x.Snapshot.Provider == provider &&
                x.Snapshot.IsActive &&
                x.Snapshot.Status == ProductSnapshotStatus.Completed)
            .Select(x => x.Projection)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> SoftDeleteBySnapshotAsync(Guid snapshotId, CancellationToken cancellationToken = default)
    {
        return _context.ProductProjections
            .Where(p => p.SnapshotId == snapshotId && !p.IsDeleted)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(p => p.IsDeleted, true)
                    .SetProperty(p => p.DeletedAt, DateTimeOffset.UtcNow),
                cancellationToken);
    }
}
