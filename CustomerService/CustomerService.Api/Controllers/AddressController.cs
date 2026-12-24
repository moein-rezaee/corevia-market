using CustomerService.Api.Contracts.Addresses;
using CustomerService.Application.Common.Pagination;
using CustomerService.Api.Contracts.Common;
using CustomerService.Application.Features.Addresses.Commands.Create;
using CustomerService.Application.Features.Addresses.Commands.Update;
using CustomerService.Application.Features.Addresses.Commands.Delete;
using CustomerService.Application.Features.Addresses.Dtos;
using CustomerService.Application.Features.Addresses.Queries.GetById;
using CustomerService.Application.Features.Addresses.Queries.GetPaged;
using CustomerService.Application.Features.Addresses.Queries.ValidateOwnership;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize(Policy = "SuperAdmin")]
public sealed class AddressController : ControllerBase
{
    private readonly IMediator _mediator;

    public AddressController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "CustomerReadAccess")]  // Allow SuperAdmin OR M2M services with customer.read scope
    [ProducesResponseType(typeof(AddressDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetAddressByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("Paged")]
    [ProducesResponseType(typeof(PagedResponse<AddressDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetAddressesPagedQuery(pageNumber, pageSize), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateAddressRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, payload);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAddressRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteAddressCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
