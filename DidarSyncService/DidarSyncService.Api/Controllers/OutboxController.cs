using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DidarSyncService.Api.Controllers;

[ApiController]
[Route("v1/api/outbox")]
public sealed class OutboxController(ISyncOutboxRepository outboxRepository) : ControllerBase
{
    private readonly ISyncOutboxRepository _outboxRepository = outboxRepository;

    [HttpGet]
    [Authorize(Policy = "DidarSyncRead")]
    [ProducesResponseType(typeof(IReadOnlyList<OutboxItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOutbox(
        [FromQuery] SyncOutboxStatus? status,
        [FromQuery] int limit,
        CancellationToken cancellationToken)
    {
        var maxItems = limit <= 0 ? 100 : limit;
        var items = await _outboxRepository.GetPageAsync(maxItems, status, cancellationToken).ConfigureAwait(false);
        return Ok(items.Select(OutboxItemResponse.FromEntity).ToList());
    }

    [HttpPost("{id:guid}/retry")]
    [Authorize(Policy = "DidarSyncWrite")]
    [ProducesResponseType(typeof(OutboxRetryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Retry(Guid id, CancellationToken cancellationToken)
    {
        var nextAttemptAt = DateTimeOffset.UtcNow;
        var updated = await _outboxRepository.RetryAsync(
            id,
            nextAttemptAt,
            source: "ManualRetry",
            cancellationToken).ConfigureAwait(false);

        if (!updated)
        {
            return NotFound();
        }

        return Ok(new OutboxRetryResponse(id, "Pending", nextAttemptAt));
    }
}

public sealed record OutboxItemResponse(
    Guid Id,
    string Type,
    string Key,
    string Status,
    int Attempt,
    DateTimeOffset NextAttemptAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastAttemptAt,
    string Source,
    string? LastErrorMessage,
    DateTimeOffset? LockedUntil,
    string? LockOwner,
    DateTimeOffset? CompletedAt)
{
    public static OutboxItemResponse FromEntity(SyncOutbox item)
    {
        return new OutboxItemResponse(
            item.Id,
            item.Type.ToString(),
            item.Key,
            item.Status.ToString(),
            item.Attempt,
            item.NextAttemptAt,
            item.CreatedAt,
            item.LastAttemptAt,
            item.Source,
            item.LastErrorMessage,
            item.LockedUntil,
            item.LockOwner,
            item.CompletedAt);
    }
}

public sealed record OutboxRetryResponse(Guid Id, string Status, DateTimeOffset NextAttemptAt);
