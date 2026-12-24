using MediatR;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Command to subscribe a device to push notifications
/// </summary>
public record SubscribePushCommand : IRequest<SubscribePushResult>
{
    /// <summary>
    /// User ID (optional for anonymous subscriptions)
    /// </summary>
    public Guid? UserId { get; init; }

    /// <summary>
    /// Phone claim from the authenticated user. Anonymous clients must leave it empty.
    /// </summary>
    public string? PhoneNumber { get; init; }
    
    /// <summary>
    /// Push service endpoint URL
    /// </summary>
    public required string Endpoint { get; init; }
    
    /// <summary>
    /// P256DH key for encryption
    /// </summary>
    public required string P256dh { get; init; }
    
    /// <summary>
    /// Auth secret for encryption
    /// </summary>
    public required string Auth { get; init; }
    
    /// <summary>
    /// Subscription expiration time (optional)
    /// </summary>
    public DateTime? ExpirationTime { get; init; }
    
    /// <summary>
    /// User agent string (optional)
    /// </summary>
    public string? UserAgent { get; init; }
    
    /// <summary>
    /// Platform (web, android, ios)
    /// </summary>
    public string? Platform { get; init; }
}

/// <summary>
/// Result of subscribe command
/// </summary>
public record SubscribePushResult
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public Guid? SubscriptionId { get; init; }
}
