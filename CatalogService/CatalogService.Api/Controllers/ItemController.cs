using System.Threading;
using System.Threading.Tasks;
using CatalogService.Api.Contracts.Common;
using CatalogService.Api.Contracts.Items;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Common.Sorting;
using CatalogService.Application.Features.Items.Commands.Delete;
using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Application.Features.Items.Queries.GetById;
using CatalogService.Application.Features.Items.Queries.GetPaged;
using CatalogService.Application.Features.Items.Queries.ValidateItems;
using CatalogService.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class ItemController : ControllerBase
{
    private readonly IMediator _mediator;

    public ItemController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetItemByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("Paged")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResponse<ItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] string? title,
        [FromQuery] string? code,
        [FromQuery] string? barcode,
        [FromQuery] bool? isActive,
        [FromQuery] bool? isSellable,
        [FromQuery] ItemSortField sortBy = ItemSortField.Title,
        [FromQuery] SortDirection sortDirection = SortDirection.Asc,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetItemsPagedQuery(
            title,
            code,
            barcode,
            isActive,
            isSellable,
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
    public async Task<IActionResult> Create([FromBody] CreateItemRequest request, CancellationToken cancellationToken)
    {
        var created = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var response = new IdResponse(created.Id);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, response);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateItemRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteItemCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Validate multiple item IDs existence in batch.
    /// Used by OrderService to check if products exist before creating orders.
    /// </summary>
    [HttpPost("ValidateBatch")]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ItemValidationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ValidateBatch([FromBody] string[] itemIds, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new ValidateItemsQuery(itemIds), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }
}
