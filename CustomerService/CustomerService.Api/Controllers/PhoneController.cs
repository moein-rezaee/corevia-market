using CustomerService.Api.Contracts.Phones;
using CustomerService.Application.Common.Pagination;
using CustomerService.Api.Contracts.Common;
using CustomerService.Application.Features.Phones.Commands.Create;
using CustomerService.Application.Features.Phones.Commands.Update;
using CustomerService.Application.Features.Phones.Commands.Delete;
using CustomerService.Application.Features.Phones.Dtos;
using CustomerService.Application.Features.Phones.Queries.GetById;
using CustomerService.Application.Features.Phones.Queries.GetPaged;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize(Policy = "SuperAdmin")]
public sealed class PhoneController : ControllerBase
{
    private readonly IMediator _mediator;

    public PhoneController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PhoneDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetPhoneByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("Paged")]
    [ProducesResponseType(typeof(PagedResponse<PhoneDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetPhonesPagedQuery(pageNumber, pageSize), cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreatePhoneRequest request, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id ?? Guid.Empty);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePhoneRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeletePhoneCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
