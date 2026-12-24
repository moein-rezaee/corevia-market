namespace NotificationService.Domain.Entities;

/// <summary>
/// Web Push Subscription entity - stores browser push subscriptions
/// </summary>
public class PushSubscription
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// User ID if authenticated, null for anonymous subscriptions
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Verified phone number associated with the authenticated user.
    /// Anonymous subscriptions must not set this value.
    /// </summary>
    public string? PhoneNumber { get; set; }
    
    /// <summary>
    /// Push service endpoint URL (from browser)
    /// </summary>
    public string Endpoint { get; set; } = default!;
    
    /// <summary>
    /// P256DH key for encryption
    /// </summary>
    public string P256dh { get; set; } = default!;
    
    /// <summary>
    /// Auth secret for encryption
    /// </summary>
    public string Auth { get; set; } = default!;
    
    /// <summary>
    /// Optional expiration time from browser
    /// </summary>
    public DateTime? ExpirationTime { get; set; }
    
    /// <summary>
    /// User agent string of the subscriber
    /// </summary>
    public string? UserAgent { get; set; }
    
    /// <summary>
    /// Platform: ios, android, web, windows, macos
    /// </summary>
    public string? Platform { get; set; }
    
    /// <summary>
    /// When the subscription was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Last time a notification was sent to this subscription
    /// </summary>
    public DateTime? LastUsedAt { get; set; }
    
    /// <summary>
    /// Is the subscription active (not expired/unsubscribed)
    /// </summary>
    public bool IsActive { get; set; } = true;
}
