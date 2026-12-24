using System.Threading;
using System.Threading.Tasks;
using CatalogService.Api.Contracts.Common;
using CatalogService.Api.Contracts.Prices;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Common.Sorting;
using CatalogService.Application.Features.Prices.Commands.Delete;
using CatalogService.Application.Features.Prices.Dtos;
using CatalogService.Application.Features.Prices.Queries.GetById;
using CatalogService.Application.Features.Prices.Queries.GetPaged;
using CatalogService.Application.Features.Prices.Queries.ResolvePriceBatch;
using CatalogService.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class PriceController : ControllerBase
{
    private readonly IMediator _mediator;

    public PriceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PriceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetPriceByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("ResolveBatch")]
    [Authorize(Policy = "CatalogValidateAccess")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ResolvedPriceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResolveBatch([FromBody] ResolvePriceBatchRequest request, CancellationToken cancellationToken)
    {
        var items = request.Items
            .Select(i => new ResolvePriceItem(i.SaleTypeId, i.ItemId, i.UnitId))
            .ToArray();

        var query = new ResolvePriceBatchQuery(items);
        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpGet("Paged")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<PriceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] string? saleTypeId,
        [FromQuery] string? itemId,
        [FromQuery] PriceSortField sortBy = PriceSortField.Fee,
        [FromQuery] SortDirection sortDirection = SortDirection.Asc,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetPricesPagedQuery(
            saleTypeId,
            itemId,
            sortBy,
            sortDirection,
            pageNumber,
            pageSize);

        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreatePriceRequest request, CancellationToken cancellationToken)
    {
        var created = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var response = new IdResponse(created.Id);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, response);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdatePriceRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeletePriceCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
