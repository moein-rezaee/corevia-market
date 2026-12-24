using MediatR;
using NotificationService.Domain.Entities;

namespace NotificationService.Application.Features.Push;

/// <summary>
/// Query to get user notification preferences
/// </summary>
public record GetPreferencesQuery : IRequest<GetPreferencesResult>
{
    /// <summary>
    /// User ID
    /// </summary>
    public required Guid UserId { get; init; }
}

/// <summary>
/// Result of get preferences query
/// </summary>
public record GetPreferencesResult
{
    public bool Found { get; init; }
    public PushNotificationPreferences? Preferences { get; init; }
}
