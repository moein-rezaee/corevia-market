using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CatalogService.Api.Contracts.Common;
using CatalogService.Api.Contracts.SaleTypes;
using CatalogService.Application.Common.Pagination;
using CatalogService.Application.Features.SaleTypes.Commands.Delete;
using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Application.Features.SaleTypes.Queries.GetAll;
using CatalogService.Application.Features.SaleTypes.Queries.GetById;
using CatalogService.Application.Features.SaleTypes.Queries.GetPaged;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class SaleTypeController : ControllerBase
{
    private readonly IMediator _mediator;

    public SaleTypeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Anonymous: the storefront's product payment-type filter needs the real
    // list of registered sale types (نقدی / یک‌ماهه) before the customer logs in.
    // Sale-type titles carry no sensitive/customer data, unlike the rest of this
    // controller's CatalogReadAccess-gated CRUD surface.
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyCollection<SaleTypeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetSaleTypesQuery(), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(SaleTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetSaleTypeByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("Paged")]
    [Authorize(Policy = "CatalogReadAccess")]
    [ProducesResponseType(typeof(PagedResponse<SaleTypeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetSaleTypesPagedQuery(pageNumber, pageSize), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateSaleTypeRequest request, CancellationToken cancellationToken)
    {
        var created = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var response = new IdResponse(created.Id);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, response);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateSaleTypeRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "CatalogServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteSaleTypeCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
