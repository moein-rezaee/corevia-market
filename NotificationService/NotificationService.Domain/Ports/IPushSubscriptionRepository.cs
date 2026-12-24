using NotificationService.Domain.Entities;

namespace NotificationService.Domain.Ports;

/// <summary>
/// Repository interface for managing push subscriptions
/// </summary>
public interface IPushSubscriptionRepository
{
    /// <summary>
    /// Add a new push subscription
    /// </summary>
    Task<PushSubscription> AddAsync(PushSubscription subscription, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get subscription by endpoint
    /// </summary>
    Task<PushSubscription?> GetByEndpointAsync(string endpoint, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get all subscriptions for a user
    /// </summary>
    Task<IEnumerable<PushSubscription>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get active subscriptions for a previously verified phone number.
    /// </summary>
    Task<IEnumerable<PushSubscription>> GetByPhoneNumberAsync(string phoneNumber, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get all active subscriptions
    /// </summary>
    Task<IEnumerable<PushSubscription>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Update subscription (e.g., mark as used)
    /// </summary>
    Task<PushSubscription> UpdateAsync(PushSubscription subscription, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Delete subscription by endpoint
    /// </summary>
    Task<bool> DeleteByEndpointAsync(string endpoint, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Delete all subscriptions for a user
    /// </summary>
    Task<int> DeleteByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Deactivate expired or failed subscriptions
    /// </summary>
    Task<int> DeactivateExpiredAsync(CancellationToken cancellationToken = default);
}
