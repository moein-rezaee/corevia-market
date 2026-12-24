using BasketService.Domain.Entities;
using BasketService.Domain.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BasketService.Infrastructure.Postgres;

internal sealed class BasketRepository : IBasketRepository
{
    private readonly BasketDbContext _dbContext;
    private readonly ILogger<BasketRepository> _logger;

    public BasketRepository(BasketDbContext dbContext, ILogger<BasketRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Basket?> GetByUserIdAsync(string userId, CancellationToken cancellationToken)
    {
        // IMPORTANT:
        // A user can have multiple baskets over time (checkout creates a new Active basket).
        // Always prefer the most recently updated Active basket to avoid returning a CheckedOut/Expired one.
        return await _dbContext.Baskets
            .Include(b => b.Items)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.Status == BasketStatus.Active)
            .ThenByDescending(b => b.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Basket> AddAsync(Basket basket, CancellationToken cancellationToken)
    {
        _dbContext.Baskets.Add(basket);
        await SaveChangesWithRecoveryAsync(cancellationToken).ConfigureAwait(false);
        return basket;
    }

    public async Task UpdateAsync(Basket basket, CancellationToken cancellationToken)
    {
        var basketEntry = _dbContext.Entry(basket);
        if (basketEntry.State == EntityState.Detached)
        {
            _dbContext.Baskets.Attach(basket);
        }
        basketEntry.State = EntityState.Modified;

        var existingItemIds = await _dbContext.BasketItems
            .AsNoTracking()
            .Where(i => i.BasketId == basket.Id)
            .Select(i => i.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var incomingItemIds = basket.Items.Select(i => i.Id).ToHashSet();
        foreach (var existingId in existingItemIds)
        {
            if (!incomingItemIds.Contains(existingId))
            {
                // DbSet.Local excludes Deleted entities. Relationship fixup can already
                // mark an item Deleted when it is removed from basket.Items; attaching a
                // default stub with the same key can then revive that tracked row with
                // Guid.Empty/quantity zero values. Inspect all tracked entries instead.
                var trackedEntry = _dbContext.ChangeTracker
                    .Entries<BasketItem>()
                    .FirstOrDefault(entry => entry.Entity.Id == existingId);
                if (trackedEntry is not null)
                {
                    trackedEntry.State = EntityState.Deleted;
                }
                else
                {
                    var stub = new BasketItem { Id = existingId, BasketId = basket.Id };
                    _dbContext.BasketItems.Attach(stub);
                    _dbContext.BasketItems.Remove(stub);
                }
            }
        }

        foreach (var item in basket.Items)
        {
            item.BasketId = basket.Id;
            var itemEntry = _dbContext.Entry(item);

            if (existingItemIds.Contains(item.Id))
            {
                if (itemEntry.State == EntityState.Detached)
                {
                    _dbContext.BasketItems.Attach(item);
                }

                itemEntry.State = EntityState.Modified;
            }
            else
            {
                if (itemEntry.State == EntityState.Detached)
                {
                    _dbContext.BasketItems.Add(item);
                }
                else
                {
                    // Explicitly mark as Added when EF is tracking the entity in a non-added state.
                    // This avoids accidental UPDATE (0 rows affected) for newly merged/added items.
                    itemEntry.State = EntityState.Added;
                }
            }
        }

        await SaveChangesWithRecoveryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> TryReactivateStaleLockedAsync(
        Guid basketId,
        DateTimeOffset staleBefore,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken)
    {
        var updated = await _dbContext.Baskets
            .Where(b => b.Id == basketId &&
                        b.Status == BasketStatus.Locked &&
                        b.UpdatedAt <= staleBefore)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.Status, BasketStatus.Active)
                .SetProperty(b => b.UpdatedAt, updatedAt), cancellationToken)
            .ConfigureAwait(false);

        if (updated > 0)
        {
            _logger.LogWarning("Recovered stale checkout lock for basket {BasketId}.", basketId);
        }

        return updated > 0;
    }

    public async Task<bool> RemoveItemAsync(
        Guid basketId,
        Guid itemId,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken)
    {
        var removedCount = await _dbContext.BasketItems
            .Where(i => i.BasketId == basketId && i.Id == itemId)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);

        if (removedCount > 0)
        {
            await _dbContext.Baskets
                .Where(b => b.Id == basketId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(b => b.UpdatedAt, updatedAt), cancellationToken)
                .ConfigureAwait(false);
        }

        return removedCount > 0;
    }

    public async Task<Basket?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Baskets
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<(IReadOnlyCollection<Basket> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Baskets.Include(b => b.Items).AsQueryable();

        var total = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var skip = (pageNumber - 1) * pageSize;
        var items = await query
            .OrderByDescending(b => b.UpdatedAt)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return (items, total);
    }

    private async Task SaveChangesWithRecoveryAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // IMPORTANT:
            // After EF concurrency failures, tracked entries stay in a failed state.
            // If not cleared, subsequent SaveChanges attempts in the same request
            // can loop on the same stale entries and never persist the real basket state.
            _logger.LogWarning(ex, "DbUpdateConcurrencyException detected in BasketRepository. Clearing ChangeTracker for retry-safe recovery.");
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }
}
