using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.SyncJobs;

internal sealed class DidarProductSnapshotDailyHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<DidarSyncOptions> syncOptions,
    IOptions<CatalogSyncOptions> catalogOptions,
    ILogger<DidarProductSnapshotDailyHostedService> logger) : BackgroundService
{
    private static readonly string[] TimeFormats = ["HH\\:mm", "HH\\:mm\\:ss"];
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly DidarSyncOptions _syncOptions = syncOptions.Value;
    private readonly CatalogSyncOptions _catalogOptions = catalogOptions.Value;
    private readonly ILogger<DidarProductSnapshotDailyHostedService> _logger = logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_syncOptions.Jobs.EnableProductSnapshotSchedule)
        {
            _logger.LogInformation("Didar product snapshot schedule is disabled.");
            return;
        }

        if (!_catalogOptions.Enabled)
        {
            _logger.LogInformation("Didar product snapshot schedule is disabled because CatalogSync is disabled.");
            return;
        }

        var runAt = ParseRunAt(_syncOptions.Jobs.ProductSnapshotRunAtLocalTime);
        var timeZone = ResolveTimeZone(_syncOptions.Jobs.ProductSnapshotScheduleTimeZoneId);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
            var nextRun = GetNextRun(now, runAt);
            var delay = nextRun - now;

            _logger.LogInformation(
                "Next Didar product snapshot sync is scheduled at {NextRun} ({TimeZone}).",
                nextRun,
                timeZone.Id);

            try
            {
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                break;
            }

            await RunScheduledFlowAsync("DailyProductSnapshotSchedule", stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task RunScheduledFlowAsync(string source, CancellationToken cancellationToken)
    {
        if (!await _gate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            _logger.LogWarning("Previous Didar product snapshot sync is still running; skipping source {Source}.", source);
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<IProductSnapshotSyncRunner>();
            await runner.RunOnceAsync(source, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Didar product snapshot sync failed for source {Source}.", source);
        }
        finally
        {
            _gate.Release();
        }
    }

    private static TimeOnly ParseRunAt(string value)
    {
        if (TimeOnly.TryParseExact(value, TimeFormats, out var runAt))
        {
            return runAt;
        }

        throw new InvalidOperationException(
            $"Invalid DidarSync:Jobs:ProductSnapshotRunAtLocalTime value '{value}'. Expected HH:mm or HH:mm:ss.");
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.Local;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new InvalidOperationException(
                $"Invalid DidarSync:Jobs:ProductSnapshotScheduleTimeZoneId value '{timeZoneId}'.",
                ex);
        }
        catch (InvalidTimeZoneException ex)
        {
            throw new InvalidOperationException(
                $"Invalid DidarSync:Jobs:ProductSnapshotScheduleTimeZoneId value '{timeZoneId}'.",
                ex);
        }
    }

    private static DateTimeOffset GetNextRun(DateTimeOffset now, TimeOnly runAt)
    {
        var runDate = DateOnly.FromDateTime(now.DateTime);
        var next = new DateTimeOffset(runDate.ToDateTime(runAt), now.Offset);

        if (next <= now)
        {
            next = next.AddDays(1);
        }

        return next;
    }
}
