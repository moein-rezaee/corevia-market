using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DidarSyncService.Infrastructure.Repositories;

internal sealed class WebhookHistoryRepository(DidarSyncDbContext context) : IWebhookHistoryRepository
{
    private readonly DidarSyncDbContext _context = context;

    public async Task<WebhookHistory> AddAsync(WebhookHistory history, CancellationToken cancellationToken = default)
    {
        _context.WebhookHistories.Add(history);
        await _context.SaveChangesAsync(cancellationToken);
        return history;
    }

    public async Task<WebhookHistory> UpdateAsync(WebhookHistory history, CancellationToken cancellationToken = default)
    {
        var existing = await _context.WebhookHistories.FirstOrDefaultAsync(h => h.Id == history.Id, cancellationToken);
        if (existing is null)
        {
            return history;
        }

        _context.Entry(existing).State = EntityState.Detached;
        _context.WebhookHistories.Update(history);
        await _context.SaveChangesAsync(cancellationToken);
        return history;
    }

    public Task<WebhookHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.WebhookHistories.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
    }
}
