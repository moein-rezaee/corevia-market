using System.Collections.Generic;
using CatalogService.Api.Contracts.Common;
using CatalogService.Api.Contracts.Stocks;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.Stocks.Commands.Delete;
using CatalogService.Application.Features.Stocks.Dtos;
using CatalogService.Application.Features.Stocks.Queries.CheckAvailabilityBatch;
using CatalogService.Application.Features.Stocks.Queries.GetAll;
using CatalogService.Application.Features.Stocks.Queries.GetById;
using CatalogService.Application.Features.Stocks.Queries.GetPaged;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class StockController : ControllerBase
{
    private readonly IMediator _mediator;

    public StockController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(IReadOnlyCollection<StockDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetStocksQuery(), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(StockDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetStockByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("CheckAvailabilityBatch")]
    [Authorize(Policy = "CatalogValidateAccess")]
    [ProducesResponseType(typeof(IReadOnlyCollection<StockAvailabilityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckAvailabilityBatch([FromBody] CheckAvailabilityBatchRequest request, CancellationToken cancellationToken)
    {
        var items = request.Items
            .Select(i => new CheckAvailabilityItem(i.ItemId, i.UnitId, i.Quantity))
            .ToArray();

        var query = new CheckAvailabilityBatchQuery(items);
        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpGet("Paged")]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(PagedResponse<StockDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetStocksPagedQuery(pageNumber, pageSize), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateStockRequest request, CancellationToken cancellationToken)
    {
        var created = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var response = new IdResponse(created.Id);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, response);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateStockRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteStockCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
