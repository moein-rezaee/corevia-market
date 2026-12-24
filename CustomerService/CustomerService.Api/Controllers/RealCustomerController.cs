using CustomerService.Api.Contracts.Common;
using CustomerService.Api.Contracts.RealCustomers;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.RealCustomers.Commands.Delete;
using CustomerService.Application.Features.RealCustomers.Dtos;
using CustomerService.Application.Features.RealCustomers.Queries.GetById;
using CustomerService.Application.Features.RealCustomers.Queries.GetPaged;
using CustomerService.Application.Features.Customers.Queries.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class RealCustomerController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    [HttpGet("{id}")]
    [Authorize(Policy = "SuperAdmin")]
    [ProducesResponseType(typeof(RealCustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRealCustomerByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("Paged")]
    [Authorize(Policy = "SuperAdmin")]
    [ProducesResponseType(typeof(PagedResponse<RealCustomerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? phone = null,
        [FromQuery] string? code = null,
        [FromQuery] string? nationalId = null,
        [FromQuery] string? firstName = null,
        [FromQuery] string? lastName = null,
        [FromQuery] RealCustomerSortField sortBy = RealCustomerSortField.FirstName,
        [FromQuery] SortDirection sortDirection = SortDirection.Asc,
        CancellationToken cancellationToken = default)
    {
        var query = new GetRealCustomersPagedQuery(
            pageNumber,
            pageSize,
            phone,
            code,
            nationalId,
            firstName,
            lastName,
            sortBy.ToCustomerSortField(),
            sortDirection);

        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "CustomerWriteAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateRealCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "SuperAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRealCustomerRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "SuperAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteRealCustomerCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
