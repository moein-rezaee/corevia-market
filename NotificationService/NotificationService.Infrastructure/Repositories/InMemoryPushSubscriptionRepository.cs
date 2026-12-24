using System.Collections.Concurrent;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Ports;

namespace NotificationService.Infrastructure.Repositories;

/// <summary>
/// In-memory implementation of push subscription repository
/// For production, replace with a database-backed implementation
/// </summary>
public class InMemoryPushSubscriptionRepository : IPushSubscriptionRepository
{
    private readonly ConcurrentDictionary<string, PushSubscription> _subscriptions = new();

    /// <inheritdoc />
    public Task<PushSubscription> AddAsync(PushSubscription subscription, CancellationToken cancellationToken = default)
    {
        if (subscription.Id == Guid.Empty)
        {
            subscription.Id = Guid.NewGuid();
        }
        
        subscription.CreatedAt = DateTime.UtcNow;
        _subscriptions[subscription.Endpoint] = subscription;
        
        return Task.FromResult(subscription);
    }

    /// <inheritdoc />
    public Task<PushSubscription?> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        _subscriptions.TryGetValue(endpoint, out var subscription);
        return Task.FromResult(subscription);
    }

    /// <inheritdoc />
    public Task<IEnumerable<PushSubscription>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var subscriptions = _subscriptions.Values
            .Where(s => s.UserId == userId)
            .ToList();
        
        return Task.FromResult<IEnumerable<PushSubscription>>(subscriptions);
    }

    public Task<IEnumerable<PushSubscription>> GetByPhoneNumberAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var subscriptions = _subscriptions.Values
            .Where(s => s.IsActive && string.Equals(s.PhoneNumber, phoneNumber, StringComparison.Ordinal))
            .ToList();
        return Task.FromResult<IEnumerable<PushSubscription>>(subscriptions);
    }

    /// <inheritdoc />
    public Task<IEnumerable<PushSubscription>> GetAllActiveAsync(CancellationToken cancellationToken = default)
    {
        var subscriptions = _subscriptions.Values
            .Where(s => s.IsActive)
            .ToList();
        
        return Task.FromResult<IEnumerable<PushSubscription>>(subscriptions);
    }

    /// <inheritdoc />
    public Task<PushSubscription> UpdateAsync(PushSubscription subscription, CancellationToken cancellationToken = default)
    {
        _subscriptions[subscription.Endpoint] = subscription;
        return Task.FromResult(subscription);
    }

    /// <inheritdoc />
    public Task<bool> DeleteByEndpointAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        var removed = _subscriptions.TryRemove(endpoint, out _);
        return Task.FromResult(removed);
    }

    /// <inheritdoc />
    public Task<int> DeleteByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var toRemove = _subscriptions.Values
            .Where(s => s.UserId == userId)
            .Select(s => s.Endpoint)
            .ToList();

        var removed = 0;
        foreach (var endpoint in toRemove)
        {
            if (_subscriptions.TryRemove(endpoint, out _))
            {
                removed++;
            }
        }

        return Task.FromResult(removed);
    }

    /// <inheritdoc />
    public Task<int> DeactivateExpiredAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var deactivated = 0;

        foreach (var subscription in _subscriptions.Values)
        {
            if (subscription.ExpirationTime.HasValue && subscription.ExpirationTime.Value < now)
            {
                subscription.IsActive = false;
                deactivated++;
            }
        }

        return Task.FromResult(deactivated);
    }
}
