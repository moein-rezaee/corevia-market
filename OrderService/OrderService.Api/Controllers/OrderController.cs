using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Api.Contracts.Common;
using OrderService.Api.Contracts.Orders;
using OrderService.Application.Common.Pagination;
using OrderService.Application.Features.Orders.Dtos;
using OrderService.Application.Features.Orders.Commands.Create;
using OrderService.Application.Features.Orders.Commands.CreateWalletTopUp;
using OrderService.Application.Features.Orders.Commands.Update;
using OrderService.Application.Features.Orders.Commands.Delete;
using OrderService.Application.Features.Orders.Commands.Batch;
using OrderService.Application.Features.Orders.Commands.Close;
using OrderService.Application.Features.Orders.Commands.UnClose;
using OrderService.Application.Features.Orders.Commands.CloseBatch;
using OrderService.Application.Features.Orders.Commands.UnCloseBatch;
using OrderService.Application.Features.Orders.Queries.GetById;
using OrderService.Application.Features.Orders.Queries.GetPaged;
using OrderService.Domain.Entities;
using System.Security.Claims;

namespace OrderService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize]
public sealed class OrderController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrderController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                     ?? User.FindFirst("sub")?.Value
                     ?? "system";
        var phoneNumber = User.FindFirst("phone")?.Value;

        var command = request.ToCommand(userId, phoneNumber);
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }

    [HttpPost("WalletTopUps")]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateWalletTopUp(
        [FromBody] CreateWalletTopUpOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request.ToCommand(), cancellationToken).ConfigureAwait(false);
        var payload = new IdResponse(result.Id);
        return CreatedAtAction(nameof(GetById), new { id = payload.Id }, payload);
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "OrdersReadAccess")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateOrderRequest request, CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(request.ToCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteOrderCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpGet("Paged")]
    [Authorize(Policy = "OrdersReadAccess")]
    [ProducesResponseType(typeof(PagedResponse<OrderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] string? customerId,
        [FromQuery] OrderStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetOrdersPagedQuery(customerId, status, pageNumber, pageSize);
        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("Batch")]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(StatusCodes.Status501NotImplemented)]
    public async Task<IActionResult> CreateBatch(CancellationToken cancellationToken)
    {
        _ = await _mediator.Send(new CreateOrdersBatchCommand(), cancellationToken).ConfigureAwait(false);
        return StatusCode(StatusCodes.Status501NotImplemented);
    }

    [HttpPost("{id}/Close")]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Close(string id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CloseOrderCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpPost("{id}/UnClose")]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnClose(string id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UnCloseOrderCommand(id), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpPut("{id}/Status")]
    [Authorize(Policy = "OrdersStatusAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(string id, [FromBody] UpdateStatusRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateOrderCommand(id, Status: request.Status);
        _ = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpPost("CloseBatch")]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CloseBatch([FromBody] OrderStatusBatchRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CloseOrdersBatchCommand(request.Ids), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpPost("UnCloseBatch")]
    [Authorize(Policy = "OrderServiceAccess")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnCloseBatch([FromBody] OrderStatusBatchRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UnCloseOrdersBatchCommand(request.Ids), cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
