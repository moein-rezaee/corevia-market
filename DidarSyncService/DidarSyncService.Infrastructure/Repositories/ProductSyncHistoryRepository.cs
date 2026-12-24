using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DidarSyncService.Infrastructure.Repositories;

internal sealed class ProductSyncHistoryRepository(DidarSyncDbContext context) : IProductSyncHistoryRepository
{
    private readonly DidarSyncDbContext _context = context;

    public async Task<ProductSyncHistory> AddAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default)
    {
        _context.ProductSyncHistories.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);
        return entry;
    }

    public async Task<ProductSyncHistory> UpdateAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default)
    {
        var existing = await _context.ProductSyncHistories.FirstOrDefaultAsync(h => h.Id == entry.Id, cancellationToken);
        if (existing is null)
        {
            return entry;
        }

        _context.Entry(existing).State = EntityState.Detached;
        _context.ProductSyncHistories.Update(entry);
        await _context.SaveChangesAsync(cancellationToken);
        return entry;
    }

    public Task<ProductSyncHistory?> GetLatestByProviderProductCodeAsync(string providerProductCode, CancellationToken cancellationToken = default)
    {
        return _context.ProductSyncHistories
            .AsNoTracking()
            .Where(h => h.ProviderProductCode == providerProductCode)
            .OrderByDescending(h => h.CompletedAt ?? h.StartedAt)
            .ThenByDescending(h => h.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductSyncHistory>> GetLatestFailedReplayCandidatesAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 500);

        var rows = await _context.ProductSyncHistories
            .AsNoTracking()
            .OrderByDescending(h => h.CompletedAt ?? h.StartedAt)
            .ThenByDescending(h => h.StartedAt)
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(h => h.ProviderProductCode)
            .Select(g => g.First())
            .Where(h => h.Status == ProductSyncStatus.Failed)
            .OrderBy(h => h.CompletedAt ?? h.StartedAt)
            .Take(limit)
            .ToList();
    }

    public Task<bool> HasCompletedInitialSyncAsync(CancellationToken cancellationToken = default)
    {
        return HasCompletedInitialSyncCoreAsync(cancellationToken);
    }

    private async Task<bool> HasCompletedInitialSyncCoreAsync(CancellationToken cancellationToken)
    {
        var latestBatchId = await _context.ProductSyncHistories
            .AsNoTracking()
            .Where(h => h.IsInitialSync && h.BatchId.HasValue)
            .OrderByDescending(h => h.CompletedAt ?? h.StartedAt)
            .ThenByDescending(h => h.StartedAt)
            .Select(h => h.BatchId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!latestBatchId.HasValue)
        {
            return false;
        }

        var latestBatch = _context.ProductSyncHistories
            .AsNoTracking()
            .Where(h => h.IsInitialSync && h.BatchId == latestBatchId.Value);

        var hasCompletedRow = await latestBatch.AnyAsync(
            h => h.Status == ProductSyncStatus.Created ||
                 h.Status == ProductSyncStatus.Updated ||
                 h.Status == ProductSyncStatus.Skipped,
            cancellationToken);

        if (!hasCompletedRow)
        {
            return false;
        }

        return !await latestBatch.AnyAsync(
            h => h.Status == ProductSyncStatus.Pending ||
                 h.Status == ProductSyncStatus.Processing ||
                 h.Status == ProductSyncStatus.Failed,
            cancellationToken);
    }

    public Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default)
    {
        return _context.ProductSyncHistories
            .Where(h => h.StartedAt < olderThan)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
