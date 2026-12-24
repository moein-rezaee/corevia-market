using MediatR;
using NotificationService.Domain.Entities;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Command to update user notification preferences
/// </summary>
public record UpdatePreferencesCommand : IRequest<UpdatePreferencesResult>
{
    /// <summary>
    /// User ID
    /// </summary>
    public required Guid UserId { get; init; }
    
    /// <summary>
    /// Receive order status notifications
    /// </summary>
    public bool Orders { get; init; } = true;
    
    /// <summary>
    /// Receive discount and promotion notifications
    /// </summary>
    public bool Discounts { get; init; } = true;
    
    /// <summary>
    /// Receive stock availability notifications
    /// </summary>
    public bool Stock { get; init; } = false;
    
    /// <summary>
    /// Receive news and updates
    /// </summary>
    public bool News { get; init; } = false;
}

/// <summary>
/// Result of update preferences command
/// </summary>
public record UpdatePreferencesResult
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public PushNotificationPreferences? Preferences { get; init; }
}
