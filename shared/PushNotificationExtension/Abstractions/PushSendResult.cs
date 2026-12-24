namespace PushNotificationExtension.Abstractions;

/// <summary>
/// Result of push notification send operation
/// </summary>
public class PushSendResult
{
    /// <summary>
    /// Whether the operation was successful
    /// </summary>
    public bool Success { get; set; }
    
    /// <summary>
    /// Number of notifications sent successfully
    /// </summary>
    public int SentCount { get; set; }
    
    /// <summary>
    /// Number of notifications that failed
    /// </summary>
    public int FailedCount { get; set; }
    
    /// <summary>
    /// Error message if failed
    /// </summary>
    public string? ErrorMessage { get; set; }
    
    /// <summary>
    /// Details per endpoint
    /// </summary>
    public Dictionary<string, bool>? EndpointResults { get; set; }
    
    public static PushSendResult Ok(int sentCount = 1) => new()
    {
        Success = true,
        SentCount = sentCount,
        FailedCount = 0
    };
    
    public static PushSendResult Failed(string message) => new()
    {
        Success = false,
        SentCount = 0,
        FailedCount = 0,
        ErrorMessage = message
    };
}
