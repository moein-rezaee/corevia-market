using Microsoft.AspNetCore.Mvc;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using NotificationService.Application.Features.Notifications.Commands.Send;
using SmsExtension.Core;

namespace NotificationService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Produces("application/json")]
[Authorize(Policy = "SuperAdmin")]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NotificationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("Send")]
    [AllowAnonymous] // OTPService calls this internally without JWT
    public async Task<IActionResult> Send([FromBody] SendSmsCommand command, CancellationToken cancellationToken)
    {
        SmsResult result = await _mediator.Send(command, cancellationToken);
        if (result.Success)
        {
            return Ok(result);
        }
        // Upstream provider failed or rejected; return 502 with concise error
        return StatusCode(StatusCodes.Status502BadGateway, result);
    }
}
