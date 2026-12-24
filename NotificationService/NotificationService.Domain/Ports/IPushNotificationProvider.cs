using NotificationService.Domain.Entities;

namespace NotificationService.Domain.Ports;

/// <summary>
/// Interface for sending push notifications via Web Push protocol
/// </summary>
public interface IPushNotificationProvider
{
    /// <summary>
    /// Send push notification to a single subscription
    /// </summary>
    /// <param name="subscription">Target subscription</param>
    /// <param name="payload">Notification payload</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if sent successfully, false if subscription is invalid/expired</returns>
    Task<bool> SendAsync(PushSubscription subscription, PushNotificationPayload payload, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Send push notification to multiple subscriptions
    /// </summary>
    /// <param name="subscriptions">Target subscriptions</param>
    /// <param name="payload">Notification payload</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Results for each subscription (endpoint -> success)</returns>
    Task<Dictionary<string, bool>> SendBatchAsync(IEnumerable<PushSubscription> subscriptions, PushNotificationPayload payload, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Send push notification to all subscriptions of a user
    /// </summary>
    Task<int> SendToUserAsync(Guid userId, PushNotificationPayload payload, CancellationToken cancellationToken = default);

    /// <summary>
    /// Send to subscriptions previously linked to a verified phone number.
    /// </summary>
    Task<int> SendToPhoneNumberAsync(string phoneNumber, PushNotificationPayload payload, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Send push notification to all active subscriptions (broadcast)
    /// </summary>
    Task<int> BroadcastAsync(PushNotificationPayload payload, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get VAPID public key for client subscription
    /// </summary>
    string GetPublicKey();
}
