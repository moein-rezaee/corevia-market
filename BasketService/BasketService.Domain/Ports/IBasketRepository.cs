namespace BasketService.Domain.Ports;

using BasketService.Domain.Entities;

public interface IBasketRepository
{
    Task<Basket?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Basket?> GetByUserIdAsync(string userId, CancellationToken cancellationToken);
    Task<Basket> AddAsync(Basket basket, CancellationToken cancellationToken);
    Task UpdateAsync(Basket basket, CancellationToken cancellationToken);
    Task<bool> TryReactivateStaleLockedAsync(
        Guid basketId,
        DateTimeOffset staleBefore,
        DateTimeOffset updatedAt,
        CancellationToken cancellationToken);
    Task<bool> RemoveItemAsync(Guid basketId, Guid itemId, DateTimeOffset updatedAt, CancellationToken cancellationToken);
    Task<(IReadOnlyCollection<Basket> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);
}
