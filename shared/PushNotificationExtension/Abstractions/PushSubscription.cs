namespace PushNotificationExtension.Abstractions;

/// <summary>
/// Push subscription entity
/// </summary>
public class PushSubscription
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// User ID (optional for anonymous subscriptions)
    /// </summary>
    public Guid? UserId { get; set; }
    
    /// <summary>
    /// Tenant ID for multi-tenant support
    /// </summary>
    public string? TenantId { get; set; }
    
    /// <summary>
    /// Push service endpoint URL
    /// </summary>
    public required string Endpoint { get; set; }
    
    /// <summary>
    /// P256DH key for encryption
    /// </summary>
    public required string P256dh { get; set; }
    
    /// <summary>
    /// Auth secret for encryption
    /// </summary>
    public required string Auth { get; set; }
    
    /// <summary>
    /// Subscription expiration time (optional)
    /// </summary>
    public DateTime? ExpirationTime { get; set; }
    
    /// <summary>
    /// User agent string (optional)
    /// </summary>
    public string? UserAgent { get; set; }
    
    /// <summary>
    /// Platform (web, android, ios)
    /// </summary>
    public string? Platform { get; set; }
    
    /// <summary>
    /// Subscription creation time
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Last time notification was sent
    /// </summary>
    public DateTime? LastUsedAt { get; set; }
    
    /// <summary>
    /// Whether the subscription is active
    /// </summary>
    public bool IsActive { get; set; } = true;
}
