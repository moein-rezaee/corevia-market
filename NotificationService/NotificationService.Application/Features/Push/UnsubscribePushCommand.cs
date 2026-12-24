using MediatR;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Command to unsubscribe a device from push notifications
/// </summary>
public record UnsubscribePushCommand : IRequest<UnsubscribePushResult>
{
    /// <summary>
    /// Push service endpoint URL to unsubscribe
    /// </summary>
    public required string Endpoint { get; init; }
}

/// <summary>
/// Result of unsubscribe command
/// </summary>
public record UnsubscribePushResult
{
    public bool Success { get; init; }
    public string? Message { get; init; }
}
