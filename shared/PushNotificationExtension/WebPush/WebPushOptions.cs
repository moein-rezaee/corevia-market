namespace PushNotificationExtension.WebPush;

/// <summary>
/// WebPush VAPID configuration options
/// Read from environment variables for security
/// </summary>
public class WebPushOptions
{
    /// <summary>
    /// VAPID Subject (mailto: URL or website URL)
    /// Identifies who is sending push notifications
    /// </summary>
    public string Subject { get; set; } = string.Empty;
    
    /// <summary>
    /// VAPID Public Key (Base64 URL encoded)
    /// Shared with clients for subscription
    /// </summary>
    public string PublicKey { get; set; } = string.Empty;
    
    /// <summary>
    /// VAPID Private Key (Base64 URL encoded)
    /// Keep secret, never expose to clients
    /// </summary>
    public string PrivateKey { get; set; } = string.Empty;
    
    /// <summary>
    /// Check if configuration is valid
    /// </summary>
    public bool IsConfigured => 
        !string.IsNullOrWhiteSpace(Subject) &&
        !string.IsNullOrWhiteSpace(PublicKey) &&
        !string.IsNullOrWhiteSpace(PrivateKey);
}
