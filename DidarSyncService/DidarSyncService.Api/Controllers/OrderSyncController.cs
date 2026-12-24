using DidarSyncService.Application.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DidarSyncService.Api.Controllers;

[ApiController]
[Route("v1/api/orders/sync")]
[Authorize(Policy = "DidarSyncWrite")]
public sealed class OrderSyncController(IDidarOrderSyncOrchestrator orderSyncOrchestrator) : ControllerBase
{
    private readonly IDidarOrderSyncOrchestrator _orderSyncOrchestrator = orderSyncOrchestrator;

    [HttpPost("run")]
    [ProducesResponseType(typeof(OrderSyncRunResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RunOrderSync(CancellationToken cancellationToken)
    {
        var result = await _orderSyncOrchestrator.SyncPendingOrdersAsync(cancellationToken).ConfigureAwait(false);
        return Ok(OrderSyncRunResponse.FromResult(result));
    }

    [HttpPost("{didarOrderId}")]
    [ProducesResponseType(typeof(OrderSyncItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SyncOrderById(string didarOrderId, CancellationToken cancellationToken)
    {
        var result = await _orderSyncOrchestrator.SyncOrderByDidarOrderIdAsync(
            didarOrderId,
            source: "ManualSingle",
            cancellationToken).ConfigureAwait(false);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(OrderSyncItemResponse.FromResult(result));
    }
}

public sealed record OrderSyncRunResponse(
    Guid BatchId,
    int Success,
    int Failed,
    int Skipped,
    int NotMapped,
    int Processed)
{
    public static OrderSyncRunResponse FromResult(OrderSyncRunResult result)
    {
        return new OrderSyncRunResponse(
            result.BatchId,
            result.Success,
            result.Failed,
            result.Skipped,
            result.NotMapped,
            result.Processed);
    }
}

public sealed record OrderSyncItemResponse(
    string DidarOrderId,
    string? OrderNumber,
    string Status,
    string? SepidarOrderId,
    string? SepidarInvoiceId,
    string? ErrorMessage)
{
    public static OrderSyncItemResponse FromResult(OrderSyncItemResult result)
    {
        return new OrderSyncItemResponse(
            result.DidarOrderId,
            result.OrderNumber,
            result.Status,
            result.SepidarOrderId,
            result.SepidarInvoiceId,
            result.ErrorMessage);
    }
}
