using System.Collections.Generic;
using CatalogService.Api.Contracts.Common;
using CatalogService.Api.Contracts.Currencies;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Currencies.Commands.Delete;
using CatalogService.Application.Features.Currencies.Dtos;
using CatalogService.Application.Features.Currencies.Queries.GetAll;
using CatalogService.Application.Features.Currencies.Queries.GetById;
using CatalogService.Application.Features.Currencies.Queries.GetPaged;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class CurrencyController : ControllerBase
{
    private readonly IMediator _mediator;

    public CurrencyController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(IReadOnlyCollection<CurrencyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetCurrenciesQuery(), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(CurrencyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetCurrencyByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("Paged")]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(PagedResponse<CurrencyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetCurrenciesPagedQuery(pageNumber, pageSize), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateCurrencyRequest request, CancellationToken cancellationToken)
    {
        var created = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var response = new IdResponse(created.Id);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, response);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateCurrencyRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteCurrencyCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
