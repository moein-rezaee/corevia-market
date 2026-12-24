using CustomerService.Api.Contracts.Common;
using CustomerService.Api.Contracts.LegalCustomers;
using CustomerService.Application.Common.Pagination;
using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.LegalCustomers.Commands.Create;
using CustomerService.Application.Features.LegalCustomers.Commands.Update;
using CustomerService.Application.Features.LegalCustomers.Commands.Delete;
using CustomerService.Application.Features.LegalCustomers.Dtos;
using CustomerService.Application.Features.Customers.Queries.GetByPhone;
using CustomerService.Application.Features.LegalCustomers.Queries.GetById;
using CustomerService.Application.Features.LegalCustomers.Queries.GetPaged;
using CustomerService.Application.Features.Customers.Queries.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize(Policy = "SuperAdmin")]
public sealed class LegalCustomerController : ControllerBase
{
    private readonly IMediator _mediator;

    public LegalCustomerController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(LegalCustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetLegalCustomerByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("Paged")]
    [ProducesResponseType(typeof(PagedResponse<LegalCustomerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? phone = null,
        [FromQuery] string? code = null,
        [FromQuery] string? economicCode = null,
        [FromQuery] string? companyName = null,
        [FromQuery] string? title = null,
        [FromQuery] LegalCustomerSortField sortBy = LegalCustomerSortField.CompanyName,
        [FromQuery] SortDirection sortDirection = SortDirection.Asc,
        CancellationToken cancellationToken = default)
    {
        var query = new GetLegalCustomersPagedQuery(
            pageNumber,
            pageSize,
            phone,
            code,
            economicCode,
            companyName,
            title,
            sortBy.ToCustomerSortField(),
            sortDirection);

        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateLegalCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLegalCustomerRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteLegalCustomerCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
