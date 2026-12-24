namespace PushNotificationExtension.Abstractions;

/// <summary>
/// Payload for push notification message
/// </summary>
public class PushNotificationPayload
{
    /// <summary>
    /// Notification title
    /// </summary>
    public required string Title { get; set; }
    
    /// <summary>
    /// Notification body text
    /// </summary>
    public required string Body { get; set; }
    
    /// <summary>
    /// Icon URL (optional, defaults to app icon)
    /// </summary>
    public string? Icon { get; set; }
    
    /// <summary>
    /// Badge icon URL for Android
    /// </summary>
    public string? Badge { get; set; }
    
    /// <summary>
    /// Large image URL
    /// </summary>
    public string? Image { get; set; }
    
    /// <summary>
    /// URL to open when notification is clicked
    /// </summary>
    public string? Url { get; set; }
    
    /// <summary>
    /// Custom tag for notification grouping
    /// </summary>
    public string? Tag { get; set; }
    
    /// <summary>
    /// Notification category/type for filtering
    /// </summary>
    public string? Category { get; set; }
    
    /// <summary>
    /// Whether to require interaction (don't auto-dismiss)
    /// </summary>
    public bool RequireInteraction { get; set; } = false;
    
    /// <summary>
    /// Whether to renotify if same tag exists
    /// </summary>
    public bool Renotify { get; set; } = false;
    
    /// <summary>
    /// Whether to vibrate (mobile)
    /// </summary>
    public bool Vibrate { get; set; } = true;
    
    /// <summary>
    /// Custom data for notification actions
    /// </summary>
    public Dictionary<string, object>? Data { get; set; }
    
    /// <summary>
    /// Action buttons
    /// </summary>
    public List<NotificationAction>? Actions { get; set; }
    
    /// <summary>
    /// Time to live in seconds (how long push service should try to deliver)
    /// </summary>
    public int? Ttl { get; set; }
    
    /// <summary>
    /// Urgency level: very-low, low, normal, high
    /// </summary>
    public string Urgency { get; set; } = "normal";
}

/// <summary>
/// Notification action button
/// </summary>
public class NotificationAction
{
    /// <summary>
    /// Action identifier
    /// </summary>
    public required string Action { get; set; }
    
    /// <summary>
    /// Button title
    /// </summary>
    public required string Title { get; set; }
    
    /// <summary>
    /// Button icon URL
    /// </summary>
    public string? Icon { get; set; }
}
