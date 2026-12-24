namespace NotificationService.Domain.Entities;

/// <summary>
/// User notification preferences - what types of notifications they want to receive
/// </summary>
public class PushNotificationPreferences
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// User ID
    /// </summary>
    public Guid UserId { get; set; }
    
    /// <summary>
    /// Receive order status notifications
    /// </summary>
    public bool Orders { get; set; } = true;
    
    /// <summary>
    /// Receive discount and promotion notifications
    /// </summary>
    public bool Discounts { get; set; } = true;
    
    /// <summary>
    /// Receive stock availability notifications
    /// </summary>
    public bool Stock { get; set; } = false;
    
    /// <summary>
    /// Receive news and updates
    /// </summary>
    public bool News { get; set; } = false;
    
    /// <summary>
    /// Last time preferences were updated
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
