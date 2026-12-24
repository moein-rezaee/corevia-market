using InvoiceService.Api.Contracts.Common;
using InvoiceService.Api.Contracts.Invoices;
using InvoiceService.Application.Common.Pagination;
using InvoiceService.Application.Features.Invoices.Commands.BasedOnOrder;
using InvoiceService.Application.Features.Invoices.Commands.BasedOnQuotation;
using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Application.Features.Invoices.Queries.GetById;
using InvoiceService.Application.Features.Invoices.Queries.GetPaged;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class InvoiceController : ControllerBase
{
    private readonly IMediator _mediator;

    public InvoiceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "InvoiceReadAccess")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetInvoiceByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("Paged")]
    [Authorize(Policy = "InvoiceReadAccess")]
    [ProducesResponseType(typeof(PagedResponse<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] string? customerId,
        [FromQuery] string? orderId,
        [FromQuery] bool? isPaid,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetInvoicesPagedQuery(
            customerId,
            orderId,
            isPaid,
            fromDate,
            toDate,
            pageNumber,
            pageSize);

        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "InvoiceWriteAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateInvoiceRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }

    [HttpPost("Batch")]
    [Authorize(Policy = "InvoiceWriteAccess")]
    [ProducesResponseType(typeof(IReadOnlyCollection<InvoiceDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateBatch([FromBody] CreateInvoicesBatchRequest request, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("BasedOnOrder")]
    [Authorize(Policy = "InvoiceWriteAccess")]
    [ProducesResponseType(StatusCodes.Status501NotImplemented)]
    public async Task<IActionResult> CreateBasedOnOrder(
        [FromBody] CreateInvoiceBasedOnOrderRequest request,
        CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        return StatusCode(StatusCodes.Status501NotImplemented);
    }

    [HttpPost("BasedOnQuotation")]
    [Authorize(Policy = "InvoiceWriteAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateBasedOnQuotation(
        [FromBody] CreateInvoiceBasedOnQuotationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }
}
