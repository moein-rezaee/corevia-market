using Microsoft.AspNetCore.Mvc;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using NotificationService.Application.Features.Push;
using NotificationService.Domain.Ports;

namespace NotificationService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Produces("application/json")]
public class PushController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IPushNotificationProvider _pushProvider;

    public PushController(IMediator mediator, IPushNotificationProvider pushProvider)
    {
        _mediator = mediator;
        _pushProvider = pushProvider;
    }

    /// <summary>
    /// Get VAPID public key for client subscription
    /// </summary>
    [HttpGet("vapid-public-key")]
    [AllowAnonymous]
    public IActionResult GetVapidPublicKey()
    {
        var publicKey = _pushProvider.GetPublicKey();
        return Ok(new { publicKey });
    }

    /// <summary>
    /// Subscribe a device to push notifications
    /// </summary>
    [HttpPost("subscribe")]
    [AllowAnonymous] // Allow anonymous subscriptions, but can link to user if authenticated
    public async Task<IActionResult> Subscribe([FromBody] SubscribeRequest request, CancellationToken cancellationToken)
    {
        // Get user ID from claims if authenticated
        Guid? userId = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var userIdClaim = User.FindFirst("sub") ?? User.FindFirst("id") ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var parsedUserId))
            {
                userId = parsedUserId;
            }
        }

        var phoneNumber = User.Identity?.IsAuthenticated == true
            ? User.FindFirst("phone_number")?.Value
              ?? User.FindFirst("phone")?.Value
              ?? User.FindFirst(System.Security.Claims.ClaimTypes.MobilePhone)?.Value
            : null;

        var command = new SubscribePushCommand
        {
            UserId = userId ?? request.UserId,
            PhoneNumber = phoneNumber,
            Endpoint = request.Endpoint,
            P256dh = request.Keys.P256dh,
            Auth = request.Keys.Auth,
            ExpirationTime = request.ExpirationTime,
            UserAgent = Request.Headers.UserAgent.ToString(),
            Platform = request.Platform
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    /// <summary>
    /// Unsubscribe a device from push notifications
    /// </summary>
    [HttpPost("unsubscribe")]
    [AllowAnonymous]
    public async Task<IActionResult> Unsubscribe([FromBody] UnsubscribeRequest request, CancellationToken cancellationToken)
    {
        var command = new UnsubscribePushCommand
        {
            Endpoint = request.Endpoint
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (result.Success)
        {
            return Ok(result);
        }

        return NotFound(result);
    }

    /// <summary>
    /// Send push notification (internal API - SuperAdmin only)
    /// </summary>
    [HttpPost("send")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> Send([FromBody] SendPushRequest request, CancellationToken cancellationToken)
    {
        var command = new SendPushCommand
        {
            UserId = request.UserId,
            Broadcast = request.Broadcast,
            Title = request.Title,
            Body = request.Body,
            Url = request.Url,
            Icon = request.Icon,
            Image = request.Image,
            Category = request.Category,
            Data = request.Data,
            Actions = request.Actions
        };

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Get user notification preferences (Admin/SuperAdmin or self)
    /// </summary>
    [HttpGet("preferences/{userId:guid}")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> GetPreferences(Guid userId, CancellationToken cancellationToken)
    {
        var query = new GetPreferencesQuery { UserId = userId };
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result.Preferences);
    }

    /// <summary>
    /// Update user notification preferences (Admin/SuperAdmin or self)
    /// </summary>
    [HttpPut("preferences/{userId:guid}")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> UpdatePreferences(Guid userId, [FromBody] PreferencesRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdatePreferencesCommand
        {
            UserId = userId,
            Orders = request.Orders,
            Discounts = request.Discounts,
            Stock = request.Stock,
            News = request.News
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (result.Success)
        {
            return Ok(result.Preferences);
        }

        return BadRequest(result);
    }

    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst("sub") ?? User.FindFirst("id") ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return userId;
        }
        return null;
    }
}

#region Request DTOs

public record SubscribeRequest
{
    public Guid? UserId { get; init; }
    public required string Endpoint { get; init; }
    public required SubscriptionKeys Keys { get; init; }
    public DateTime? ExpirationTime { get; init; }
    public string? Platform { get; init; }
}

public record SubscriptionKeys
{
    public required string P256dh { get; init; }
    public required string Auth { get; init; }
}

public record UnsubscribeRequest
{
    public required string Endpoint { get; init; }
}

public record SendPushRequest
{
    public Guid? UserId { get; init; }
    public bool Broadcast { get; init; }
    public required string Title { get; init; }
    public required string Body { get; init; }
    public string? Url { get; init; }
    public string? Icon { get; init; }
    public string? Image { get; init; }
    public string? Category { get; init; }
    public Dictionary<string, object>? Data { get; init; }
    public List<NotificationService.Domain.Entities.NotificationAction>? Actions { get; init; }
}

public record PreferencesRequest
{
    public bool Orders { get; init; } = true;
    public bool Discounts { get; init; } = true;
    public bool Stock { get; init; } = false;
    public bool News { get; init; } = false;
}

#endregion
