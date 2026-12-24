using InvoiceService.Api.Contracts.Common;
using InvoiceService.Api.Contracts.Receipts;
using InvoiceService.Application.Features.Receipts.Queries.GetByQuotationId;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
public sealed class ReceiptController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReceiptController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("BasedOnInvoice")]
    [Authorize(Policy = "InvoiceWriteAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateBasedOnInvoice(
        [FromBody] CreateReceiptBasedOnInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return StatusCode(StatusCodes.Status201Created, new IdResponse(result.Id));
    }

    [HttpPost]
    [Authorize(Policy = "InvoiceWriteAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateStandalone(
        [FromBody] CreateStandaloneReceiptRequest request,
        CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return StatusCode(StatusCodes.Status201Created, new IdResponse(result.Id));
    }

    // Read-only status check for Sync's order-completion checkpoint (Feature 6):
    // the Woo quotation-receipt flow creates the receipt asynchronously (see
    // docs/specs/woo-quotation-receipt-flow.md), so Sync polls this instead of
    // creating a receipt itself. 404 means "not created yet", not an error.
    // Only the read policy applies: a class-level write policy used to be combined with it
    // (ASP.NET Core ANDs every [Authorize] attribute), which made this read-only check
    // return 403 for the Sync client that only has invoices.read.
    [HttpGet("ByQuotation/{quotationId}")]
    [Authorize(Policy = "InvoiceReadAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByQuotationId(string quotationId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetReceiptByQuotationIdQuery(quotationId), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(new IdResponse(result.ReceiptId));
    }
}
