using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Application.Common.Pagination;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Application.Features.Orders.Queries.GetById;
using OrderService.Application.Features.Orders.Queries.GetPaged;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using OrderService.Api.Contracts.Common;
using OrderService.Api.Contracts.Orders;
using OrderService.Application.Features.Orders.Commands.Create;

namespace OrderService.Api.Controllers;

[ApiController]
[Route("v1/api/Me")]
[Authorize(Policy = "OrderSelf")]
public sealed class MeController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICustomerResolver _customerResolver;

    public MeController(IMediator mediator, ICustomerResolver customerResolver)
    {
        _mediator = mediator;
        _customerResolver = customerResolver;
    }

    [HttpGet("Orders")]
    [ProducesResponseType(typeof(PagedResponse<OrderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] OrderStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool fresh = false,
        CancellationToken cancellationToken = default)
    {
        var customerId = await GetCurrentCustomerIdAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            // No customer found for this phone - return empty list
            return Ok(new PagedResponse<OrderDto>([], pageNumber, pageSize, 0));
        }

        var query = new GetOrdersPagedQuery(customerId, status, pageNumber, pageSize, fresh);
        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("Orders")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateMyOrder([FromBody] CreateMyOrderRequest request, CancellationToken cancellationToken)
    {
        var customerId = await GetCurrentCustomerIdAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "مشتری یافت نشد",
                Detail = "مشتری مرتبط با این حساب کاربری پیدا نشد."
            });
        }

        var userId = GetCurrentUserId() ?? string.Empty;
        var phoneNumber = User.FindFirst("phone")?.Value;
        var command = request.ToCommand(userId, phoneNumber, customerId);
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetMyOrderById), new { id = payload.Id }, payload);
    }

    [HttpGet("Orders/{id}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyOrderById(string id, CancellationToken cancellationToken)
    {
        var customerId = await GetCurrentCustomerIdAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return NotFound();
        }

        var result = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken).ConfigureAwait(false);
        if (result is null)
        {
            return NotFound();
        }

        // Verify this order belongs to the current customer
        if (!string.Equals(result.CustomerId, customerId, StringComparison.OrdinalIgnoreCase))
        {
            return NotFound();
        }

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

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
