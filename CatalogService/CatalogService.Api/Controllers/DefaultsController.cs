using CatalogService.Application.Features.Defaults.Dtos;
using CatalogService.Application.Features.Defaults.Queries.GetDefaults;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Api.Controllers;

/// <summary>
/// Controller to expose default values for Currency, Stock, and SaleType.
/// Used by OrderService to fetch defaults from database.
/// </summary>
[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class DefaultsController : ControllerBase
{
	private readonly IMediator _mediator;

	public DefaultsController(IMediator mediator)
	{
		_mediator = mediator;
	}

	/// <summary>
	/// Get default Currency, Stock, and SaleType IDs.
	/// </summary>
	[HttpGet]
	[Authorize(Policy = "CatalogReadAccess")]
	[ProducesResponseType(typeof(DefaultsDto), StatusCodes.Status200OK)]
	public async Task<IActionResult> Get(CancellationToken cancellationToken)
	{
		var result = await _mediator.Send(new GetDefaultsQuery(), cancellationToken).ConfigureAwait(false);
		return Ok(result);
	}
}
