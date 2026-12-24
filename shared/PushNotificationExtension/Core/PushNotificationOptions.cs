namespace PushNotificationExtension.Core;

/// <summary>
/// Push notification default options
/// </summary>
public class PushNotificationOptions
{
    /// <summary>
    /// Default provider name (e.g., "WebPush")
    /// </summary>
    public string DefaultProvider { get; set; } = "WebPush";
    
    /// <summary>
    /// Default icon URL for notifications
    /// </summary>
    public string? DefaultIcon { get; set; }
    
    /// <summary>
    /// Default badge URL for notifications
    /// </summary>
    public string? DefaultBadge { get; set; }
    
    /// <summary>
    /// Default TTL in seconds
    /// </summary>
    public int DefaultTtl { get; set; } = 86400; // 24 hours
}
