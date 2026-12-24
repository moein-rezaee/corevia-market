using BasketService.Domain.Entities;
using BasketService.Domain.Enums;
using BasketService.Domain.Ports;
using ErrorHandling.Core.Exceptions;

namespace BasketService.Application.Features.Baskets.Helpers;

public static class BasketCheckoutLockRecovery
{
    public static readonly TimeSpan StaleLockThreshold = TimeSpan.FromMinutes(5);

    public static async Task EnsureNotLockedAsync(
        IBasketRepository repository,
        Basket basket,
        string conflictCode,
        string conflictMessage,
        CancellationToken cancellationToken)
    {
        if (basket.Status != BasketStatus.Locked)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var staleBefore = now - StaleLockThreshold;
        var recovered = await repository.TryReactivateStaleLockedAsync(
                basket.Id,
                staleBefore,
                now,
                cancellationToken)
            .ConfigureAwait(false);

        if (!recovered)
        {
            throw new ConflictException(conflictMessage, conflictCode);
        }

        basket.Status = BasketStatus.Active;
        basket.UpdatedAt = now;
    }
}
