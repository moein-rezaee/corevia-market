namespace PushNotificationExtension.Abstractions;

/// <summary>
/// Interface for sending push notifications
/// Port in Ports and Adapters pattern
/// </summary>
public interface IPushNotificationService
{
    /// <summary>
    /// Send push notification to a single subscription
    /// </summary>
    /// <param name="subscription">Target subscription</param>
    /// <param name="payload">Notification payload</param>
    /// <param name="tenantId">Optional tenant ID for multi-tenant</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if sent successfully, false if subscription is invalid/expired</returns>
    Task<bool> SendAsync(
        PushSubscription subscription, 
        PushNotificationPayload payload, 
        string? tenantId = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Send push notification to multiple subscriptions
    /// </summary>
    /// <param name="subscriptions">Target subscriptions</param>
    /// <param name="payload">Notification payload</param>
    /// <param name="tenantId">Optional tenant ID for multi-tenant</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Results for each subscription (endpoint -> success)</returns>
    Task<PushSendResult> SendBatchAsync(
        IEnumerable<PushSubscription> subscriptions, 
        PushNotificationPayload payload, 
        string? tenantId = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get VAPID public key for client subscription
    /// </summary>
    /// <param name="tenantId">Optional tenant ID for multi-tenant</param>
    string GetPublicKey(string? tenantId = null);
    
    /// <summary>
    /// Provider name (e.g., "WebPush", "Firebase", etc.)
    /// </summary>
    string ProviderName { get; }
}
