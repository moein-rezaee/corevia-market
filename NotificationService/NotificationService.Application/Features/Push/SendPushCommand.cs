using MediatR;
using NotificationService.Domain.Entities;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Command to send push notification to specific targets
/// </summary>
public record SendPushCommand : IRequest<SendPushResult>
{
    /// <summary>
    /// Target user ID (optional - use for user-specific notifications)
    /// </summary>
    public Guid? UserId { get; init; }
    
    /// <summary>
    /// Broadcast to all subscribers (if true, UserId is ignored)
    /// </summary>
    public bool Broadcast { get; init; } = false;
    
    /// <summary>
    /// Notification title
    /// </summary>
    public required string Title { get; init; }
    
    /// <summary>
    /// Notification body text
    /// </summary>
    public required string Body { get; init; }
    
    /// <summary>
    /// URL to open when clicked
    /// </summary>
    public string? Url { get; init; }
    
    /// <summary>
    /// Icon URL
    /// </summary>
    public string? Icon { get; init; }
    
    /// <summary>
    /// Large image URL
    /// </summary>
    public string? Image { get; init; }
    
    /// <summary>
    /// Notification category for filtering
    /// </summary>
    public string? Category { get; init; }
    
    /// <summary>
    /// Custom data
    /// </summary>
    public Dictionary<string, object>? Data { get; init; }
    
    /// <summary>
    /// Action buttons
    /// </summary>
    public List<NotificationAction>? Actions { get; init; }
}

/// <summary>
/// Result of send push command
/// </summary>
public record SendPushResult
{
    public bool Success { get; init; }
    public int SentCount { get; init; }
    public int FailedCount { get; init; }
    public string? Message { get; init; }
}
