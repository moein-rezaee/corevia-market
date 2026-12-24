using CatalogService.Application.Features.CheckoutValidation.Dtos;
using CatalogService.Application.Features.CheckoutValidation.Queries.CheckoutValidate;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CatalogService.Api.Controllers;

[ApiController]
[Route("v1/api/Catalog")]
public sealed class CheckoutValidationController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<CheckoutValidationController> _logger;

    public CheckoutValidationController(IMediator mediator, ILogger<CheckoutValidationController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Validate basket items for checkout (quantity availability and current prices)
    /// </summary>
    [HttpPost("CheckoutValidate")]
    [Authorize(Policy = "CatalogValidateAccess")]
    [ProducesResponseType(typeof(CheckoutValidateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CheckoutValidate([FromBody] CheckoutValidateRequest request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("[CheckoutValidate] Received request: {Request}", JsonSerializer.Serialize(request));
        _logger.LogInformation("[CheckoutValidate] Items count: {Count}, Items is null: {IsNull}",
            request.Items?.Count ?? 0, request.Items == null);

        var query = new CheckoutValidateQuery(request.Items ?? new List<CheckoutValidateItemRequest>());
        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }
}
