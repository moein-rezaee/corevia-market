using DidarSyncService.Application.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DidarSyncService.Api.Controllers;

[ApiController]
[Route("v1/api/products/sync")]
[Authorize(Policy = "DidarSyncWrite")]
public sealed class ProductSyncController(
    IProductSnapshotBuilder snapshotBuilder,
    IDidarProductSyncOrchestrator productSyncOrchestrator) : ControllerBase
{
    private readonly IProductSnapshotBuilder _snapshotBuilder = snapshotBuilder;
    private readonly IDidarProductSyncOrchestrator _productSyncOrchestrator = productSyncOrchestrator;

    [HttpPost("snapshot")]
    [ProducesResponseType(typeof(ProductSnapshotResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuildSnapshot(CancellationToken cancellationToken)
    {
        var snapshot = await _snapshotBuilder.BuildSnapshotAsync(cancellationToken).ConfigureAwait(false);
        return Ok(new ProductSnapshotResponse(
            snapshot.Id,
            snapshot.Provider,
            snapshot.Version,
            snapshot.Status.ToString(),
            snapshot.IsActive,
            snapshot.TotalProducts,
            snapshot.FailedProducts,
            snapshot.StartedAt,
            snapshot.CompletedAt,
            snapshot.ErrorMessage));
    }

    [HttpPost("run")]
    [ProducesResponseType(typeof(ProductSyncRunResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RunProductSync(CancellationToken cancellationToken)
    {
        var result = await _productSyncOrchestrator.SyncActiveSnapshotAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        return Ok(ProductSyncRunResponse.FromResult(result));
    }

    [HttpPost("{code}")]
    [ProducesResponseType(typeof(ProductSyncItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SyncProductByCode(string code, CancellationToken cancellationToken)
    {
        var result = await _productSyncOrchestrator.SyncSingleByCodeAsync(
            code,
            source: "ManualSingle",
            cancellationToken).ConfigureAwait(false);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(ProductSyncItemResponse.FromResult(result));
    }
}

public sealed record ProductSnapshotResponse(
    Guid Id,
    string Provider,
    int Version,
    string Status,
    bool IsActive,
    int TotalProducts,
    int FailedProducts,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    string? ErrorMessage);

public sealed record ProductSyncRunResponse(
    Guid BatchId,
    int Created,
    int Updated,
    int Failed,
    int Skipped,
    int Processed)
{
    public static ProductSyncRunResponse FromResult(ProductSyncRunResult result)
    {
        return new ProductSyncRunResponse(
            result.BatchId,
            result.Created,
            result.Updated,
            result.Failed,
            result.Skipped,
            result.Processed);
    }
}

public sealed record ProductSyncItemResponse(
    string ProviderProductCode,
    string? DidarProductId,
    string Status,
    string? ErrorMessage)
{
    public static ProductSyncItemResponse FromResult(ProductSyncItemResult result)
    {
        return new ProductSyncItemResponse(
            result.ProviderProductCode,
            result.DidarProductId,
            result.Status,
            result.ErrorMessage);
    }
}
