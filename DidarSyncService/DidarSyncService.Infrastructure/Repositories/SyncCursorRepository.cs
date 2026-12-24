using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DidarSyncService.Infrastructure.Repositories;

internal sealed class SyncCursorRepository(DidarSyncDbContext context) : ISyncCursorRepository
{
    private readonly DidarSyncDbContext _context = context;

    public Task<SyncCursor?> GetAsync(string name, CancellationToken cancellationToken = default)
    {
        return _context.SyncCursors.AsNoTracking().FirstOrDefaultAsync(c => c.Name == name, cancellationToken);
    }

    public async Task<SyncCursor> UpsertAsync(SyncCursor cursor, CancellationToken cancellationToken = default)
    {
        var existing = await _context.SyncCursors.FirstOrDefaultAsync(c => c.Name == cursor.Name, cancellationToken);
        var value = cursor with { Id = existing?.Id ?? cursor.Id, UpdatedAt = DateTimeOffset.UtcNow };

        if (existing is null)
        {
            _context.SyncCursors.Add(value);
        }
        else
        {
            _context.Entry(existing).State = EntityState.Detached;
            _context.SyncCursors.Update(value);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return value;
    }
}
