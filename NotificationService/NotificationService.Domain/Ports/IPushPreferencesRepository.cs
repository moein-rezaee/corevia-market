using NotificationService.Domain.Entities;

namespace NotificationService.Domain.Ports;

/// <summary>
/// Repository interface for managing push notification preferences
/// </summary>
public interface IPushPreferencesRepository
{
    /// <summary>
    /// Get preferences for a user
    /// </summary>
    Task<PushNotificationPreferences?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Create or update user preferences
    /// </summary>
    Task<PushNotificationPreferences> UpsertAsync(PushNotificationPreferences preferences, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Delete preferences for a user
    /// </summary>
    Task<bool> DeleteByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
