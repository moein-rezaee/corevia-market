using System.Security.Claims;
using InvoiceService.Application.Common.Pagination;
using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Application.Features.Invoices.Queries.GetById;
using InvoiceService.Application.Features.Invoices.Queries.GetPaged;
using InvoiceService.Application.Features.Invoices.Queries.GetPurchaseAnalysis;
using InvoiceService.Domain.Ports;
using InvoiceService.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceService.Api.Controllers;

[ApiController]
[Route("v1/api/Me/Invoices")]
[Authorize(Policy = "InvoiceSelf")]
public sealed class MeController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICustomerResolver _customerResolver;

    public MeController(IMediator mediator, ICustomerResolver customerResolver)
    {
        _mediator = mediator;
        _customerResolver = customerResolver;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyInvoices(
        [FromQuery] string? orderId,
        [FromQuery] bool? isPaid,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool fresh = false,
        CancellationToken cancellationToken = default)
    {
        var customerId = await GetCurrentCustomerIdAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            // No customer found for this phone - return empty list
            return Ok(new PagedResponse<InvoiceDto>([], pageNumber, pageSize, 0));
        }

        var query = new GetInvoicesPagedQuery(
            customerId,
            orderId,
            isPaid,
            fromDate,
            toDate,
            pageNumber,
            pageSize,
            fresh);

        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyInvoiceById(string id, CancellationToken cancellationToken)
    {
        var customerId = await GetCurrentCustomerIdAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return NotFound();
        }

        var result = await _mediator.Send(new GetInvoiceByIdQuery(id), cancellationToken).ConfigureAwait(false);
        if (result is null)
        {
            return NotFound();
        }

        // Verify this invoice belongs to the current customer
        if (!string.Equals(result.CustomerId, customerId, StringComparison.OrdinalIgnoreCase))
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet("PurchaseAnalysis")]
    [ProducesResponseType(typeof(PagedResponse<PurchaseAnalysisDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPurchaseAnalysis(
        [FromQuery] TimeframeFilter timeframe = TimeframeFilter.OneMonth,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var customerId = await GetCurrentCustomerIdAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            // No customer found for this phone - return empty list
            return Ok(new PagedResponse<PurchaseAnalysisDto>([], pageNumber, pageSize, 0));
        }

        var query = new GetPurchaseAnalysisQuery(customerId, timeframe, pageNumber, pageSize);
        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    /// <summary>
    /// Gets the current user's phone from JWT claims and resolves the Sepidar CustomerId.
    /// </summary>
    private async Task<string?> GetCurrentCustomerIdAsync(CancellationToken cancellationToken)
    {
        var phone = User.FindFirstValue("phone");
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        return await _customerResolver.GetCustomerIdByPhoneAsync(phone, cancellationToken).ConfigureAwait(false);
    }
}
