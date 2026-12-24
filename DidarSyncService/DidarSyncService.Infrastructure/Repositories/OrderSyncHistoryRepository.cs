using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DidarSyncService.Infrastructure.Repositories;

internal sealed class OrderSyncHistoryRepository(DidarSyncDbContext context) : IOrderSyncHistoryRepository
{
    private readonly DidarSyncDbContext _context = context;

    public async Task<OrderSyncHistory> AddAsync(OrderSyncHistory entry, CancellationToken cancellationToken = default)
    {
        _context.OrderSyncHistories.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);
        return entry;
    }

    public async Task<OrderSyncHistory> UpdateAsync(OrderSyncHistory entry, CancellationToken cancellationToken = default)
    {
        var existing = await _context.OrderSyncHistories.FirstOrDefaultAsync(h => h.Id == entry.Id, cancellationToken);
        if (existing is null)
        {
            return entry;
        }

        _context.Entry(existing).State = EntityState.Detached;
        _context.OrderSyncHistories.Update(entry);
        await _context.SaveChangesAsync(cancellationToken);
        return entry;
    }

    public Task<bool> HasBeenSyncedAsync(string didarOrderId, CancellationToken cancellationToken = default)
    {
        return _context.OrderSyncHistories
            .AsNoTracking()
            .AnyAsync(h => h.DidarOrderId == didarOrderId && h.Status == OrderSyncStatus.Success, cancellationToken);
    }

    public Task<OrderSyncHistory?> GetLatestByDidarOrderIdAsync(string didarOrderId, CancellationToken cancellationToken = default)
    {
        return _context.OrderSyncHistories
            .AsNoTracking()
            .Where(h => h.DidarOrderId == didarOrderId)
            .OrderByDescending(h => h.CompletedAt ?? h.StartedAt)
            .ThenByDescending(h => h.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<OrderSyncHistory>> GetRetryableAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 500);
        var retryableStatuses = new[] { OrderSyncStatus.Pending, OrderSyncStatus.Processing, OrderSyncStatus.Failed, OrderSyncStatus.NotMapped };

        var rows = await _context.OrderSyncHistories
            .AsNoTracking()
            .OrderByDescending(h => h.CompletedAt ?? h.StartedAt)
            .ThenByDescending(h => h.StartedAt)
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(h => h.DidarOrderId)
            .Select(g => g.First())
            .Where(h => retryableStatuses.Contains(h.Status))
            .OrderBy(h => h.StartedAt)
            .Take(limit)
            .ToList();
    }

    public Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default)
    {
        return _context.OrderSyncHistories
            .Where(h => h.StartedAt < olderThan)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
