using System.Collections.Concurrent;
using CatalogService.Api.Contracts.Products;
using CatalogService.Application.Features.Products.Queries.GetProductsWithoutImageReport;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CatalogService.Api.Services.Products;

public interface IWithoutImageExcelReportJobService
{
    Task<WithoutImageExcelReportStatusResponse> GetStatusOrStartAsync(string? trackId, Func<string, string?> downloadUrlFactory, CancellationToken cancellationToken);
    Task<WithoutImageExcelDownloadResult> GetDownloadAsync(string trackId, CancellationToken cancellationToken);
}

public sealed record WithoutImageExcelDownloadResult(
    bool Success,
    int StatusCode,
    string Message,
    byte[]? Content,
    string? FileName);

internal sealed class WithoutImageExcelReportJobService : IWithoutImageExcelReportJobService
{
    private const string PendingStatus = "pending";
    private const string SuccessStatus = "success";
    private const string FailedStatus = "failed";

    private static readonly TimeSpan Retention = TimeSpan.FromHours(2);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WithoutImageExcelReportJobService> _logger;
    private readonly ConcurrentDictionary<string, ReportJobEntry> _jobs = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _startGate = new(1, 1);
    private readonly object _sync = new();

    private string? _activeTrackId;

    public WithoutImageExcelReportJobService(
        IServiceScopeFactory scopeFactory,
        ILogger<WithoutImageExcelReportJobService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<WithoutImageExcelReportStatusResponse> GetStatusOrStartAsync(
        string? trackId,
        Func<string, string?> downloadUrlFactory,
        CancellationToken cancellationToken)
    {
        CleanupExpired();

        if (!string.IsNullOrWhiteSpace(trackId))
        {
            if (_jobs.TryGetValue(trackId.Trim(), out var existing))
            {
                return Map(existing, downloadUrlFactory);
            }

            return new WithoutImageExcelReportStatusResponse(
                TrackId: trackId.Trim(),
                Status: FailedStatus,
                Message: "شناسه پیگیری معتبر نیست یا منقضی شده است.",
                DownloadUrl: null,
                RequestedAtUtc: DateTimeOffset.UtcNow,
                CompletedAtUtc: DateTimeOffset.UtcNow);
        }

        if (TryGetActivePending(out var active))
        {
            return Map(active!, downloadUrlFactory);
        }

        await _startGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (TryGetActivePending(out active))
            {
                return Map(active!, downloadUrlFactory);
            }

            var newEntry = new ReportJobEntry
            {
                TrackId = Guid.NewGuid().ToString("N"),
                Status = PendingStatus,
                Message = "درخواست ثبت شد. گزارش در حال تولید است.",
                RequestedAtUtc = DateTimeOffset.UtcNow
            };

            _jobs[newEntry.TrackId] = newEntry;
            lock (_sync)
            {
                _activeTrackId = newEntry.TrackId;
            }

            _ = Task.Run(() => ExecuteAsync(newEntry.TrackId), CancellationToken.None);
            return Map(newEntry, downloadUrlFactory);
        }
        finally
        {
            _startGate.Release();
        }
    }

    public Task<WithoutImageExcelDownloadResult> GetDownloadAsync(string trackId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CleanupExpired();

        if (!_jobs.TryGetValue(trackId.Trim(), out var entry))
        {
            return Task.FromResult(new WithoutImageExcelDownloadResult(
                Success: false,
                StatusCode: StatusCodes.Status404NotFound,
                Message: "شناسه پیگیری معتبر نیست یا منقضی شده است.",
                Content: null,
                FileName: null));
        }

        if (string.Equals(entry.Status, PendingStatus, StringComparison.Ordinal))
        {
            return Task.FromResult(new WithoutImageExcelDownloadResult(
                Success: false,
                StatusCode: StatusCodes.Status409Conflict,
                Message: "گزارش هنوز آماده نشده است. چند لحظه دیگر دوباره تلاش کنید.",
                Content: null,
                FileName: null));
        }

        if (string.Equals(entry.Status, FailedStatus, StringComparison.Ordinal))
        {
            return Task.FromResult(new WithoutImageExcelDownloadResult(
                Success: false,
                StatusCode: StatusCodes.Status422UnprocessableEntity,
                Message: entry.Message,
                Content: null,
                FileName: null));
        }

        return Task.FromResult(new WithoutImageExcelDownloadResult(
            Success: true,
            StatusCode: StatusCodes.Status200OK,
            Message: "گزارش آماده دانلود است.",
            Content: entry.Content,
            FileName: entry.FileName));
    }

    private bool TryGetActivePending(out ReportJobEntry? entry)
    {
        entry = null;

        string? activeTrackId;
        lock (_sync)
        {
            activeTrackId = _activeTrackId;
        }

        if (string.IsNullOrWhiteSpace(activeTrackId))
        {
            return false;
        }

        if (!_jobs.TryGetValue(activeTrackId, out var active))
        {
            return false;
        }

        if (!string.Equals(active.Status, PendingStatus, StringComparison.Ordinal))
        {
            return false;
        }

        entry = active;
        return true;
    }

    private async Task ExecuteAsync(string trackId)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var rows = await mediator.Send(new GetProductsWithoutImageReportQuery(), CancellationToken.None).ConfigureAwait(false);
            var bytes = WithoutImageExcelReportBuilder.BuildWorkbook(rows);
            var finishedAt = DateTimeOffset.UtcNow;

            if (_jobs.TryGetValue(trackId, out var entry))
            {
                entry.Status = SuccessStatus;
                entry.Message = "گزارش آماده دانلود است.";
                entry.CompletedAtUtc = finishedAt;
                entry.Content = bytes;
                entry.FileName = $"catalog-products-without-images-{finishedAt:yyyyMMddHHmmss}.xls";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate without-image Excel report for trackId {TrackId}", trackId);

            if (_jobs.TryGetValue(trackId, out var entry))
            {
                entry.Status = FailedStatus;
                entry.Message = "تولید فایل اکسل ناموفق بود. لطفاً چند لحظه دیگر دوباره تلاش کنید.";
                entry.CompletedAtUtc = DateTimeOffset.UtcNow;
                entry.Content = null;
                entry.FileName = null;
            }
        }
        finally
        {
            lock (_sync)
            {
                if (string.Equals(_activeTrackId, trackId, StringComparison.OrdinalIgnoreCase))
                {
                    _activeTrackId = null;
                }
            }
        }
    }

    private WithoutImageExcelReportStatusResponse Map(ReportJobEntry entry, Func<string, string?> downloadUrlFactory)
    {
        var downloadUrl = string.Equals(entry.Status, SuccessStatus, StringComparison.Ordinal)
            ? downloadUrlFactory(entry.TrackId)
            : null;

        return new WithoutImageExcelReportStatusResponse(
            TrackId: entry.TrackId,
            Status: entry.Status,
            Message: entry.Message,
            DownloadUrl: downloadUrl,
            RequestedAtUtc: entry.RequestedAtUtc,
            CompletedAtUtc: entry.CompletedAtUtc);
    }

    private void CleanupExpired()
    {
        var threshold = DateTimeOffset.UtcNow.Subtract(Retention);
        foreach (var kvp in _jobs)
        {
            var entry = kvp.Value;
            if (string.Equals(entry.Status, PendingStatus, StringComparison.Ordinal))
            {
                continue;
            }

            var completedAt = entry.CompletedAtUtc ?? entry.RequestedAtUtc;
            if (completedAt >= threshold)
            {
                continue;
            }

            _jobs.TryRemove(kvp.Key, out _);
        }
    }

    private sealed class ReportJobEntry
    {
        public required string TrackId { get; init; }
        public required string Status { get; set; }
        public required string Message { get; set; }
        public DateTimeOffset RequestedAtUtc { get; init; }
        public DateTimeOffset? CompletedAtUtc { get; set; }
        public byte[]? Content { get; set; }
        public string? FileName { get; set; }
    }
}
