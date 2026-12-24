using System.Linq;
using DataSyncExtension.Abstractions;
using DataSyncExtension.Core.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DataSyncExtension.Core;

internal sealed class DataSyncHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IReadOnlyCollection<DataSyncJobRegistration> _registrations;
    private readonly DataSyncOptions _options;
    private readonly ILogger<DataSyncHostedService> _logger;

    public DataSyncHostedService(
        IServiceScopeFactory scopeFactory,
        IEnumerable<DataSyncJobRegistration> registrations,
        IOptions<DataSyncOptions> options,
        ILogger<DataSyncHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _registrations = registrations.ToArray();
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_registrations.Count == 0)
        {
            _logger.LogInformation("No data sync jobs registered.");
            return;
        }

        var schedules = await BuildSchedulesAsync(stoppingToken).ConfigureAwait(false);
        if (schedules.Count == 0)
        {
            _logger.LogWarning("No enabled data sync schedules resolved.");
            return;
        }

        var tasks = schedules.Select(schedule => RunScheduleAsync(schedule, stoppingToken));
        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private async Task<IReadOnlyCollection<DataSyncJobSchedule>> BuildSchedulesAsync(CancellationToken cancellationToken)
    {
        var schedules = new List<DataSyncJobSchedule>();

        foreach (var registration in _registrations)
        {
            using var scope = _scopeFactory.CreateScope();
            var job = scope.ServiceProvider.GetService(registration.JobType) as IDataSyncJob;
            if (job is null)
            {
                _logger.LogWarning("Unable to resolve data sync job for type {JobType}", registration.JobType.FullName);
                continue;
            }

            var jobOptions = ResolveOptions(job);
            if (!jobOptions.Enabled)
            {
                _logger.LogInformation("Data sync job {JobName} disabled via configuration.", job.Name);
                continue;
            }

            var schedule = new DataSyncJobSchedule(job.Name, registration.JobType, jobOptions, job.DefaultInterval);
            schedules.Add(schedule);
        }

        return schedules;
    }

    private DataSyncJobOptions ResolveOptions(IDataSyncJob job)
    {
        if (_options.Jobs.TryGetValue(job.Name, out var configured))
        {
            return configured;
        }

        return new DataSyncJobOptions
        {
            IntervalSeconds = (int)Math.Max(job.DefaultInterval.TotalSeconds, 1),
            Enabled = true,
            RunOnStartup = true
        };
    }

    private async Task RunScheduleAsync(DataSyncJobSchedule schedule, CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting data sync job {JobName} with interval {Interval}", schedule.JobName, schedule.Interval);

        if (schedule.Options.RunOnStartup)
        {
            await ExecuteOnceAsync(schedule, stoppingToken).ConfigureAwait(false);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(schedule.Interval, stoppingToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                break;
            }

            await ExecuteOnceAsync(schedule, stoppingToken).ConfigureAwait(false);
        }

        _logger.LogInformation("Stopping data sync job {JobName}", schedule.JobName);
    }

    private async Task ExecuteOnceAsync(DataSyncJobSchedule schedule, CancellationToken cancellationToken)
    {
        if (!schedule.Gate.Wait(0))
        {
            _logger.LogWarning("Previous execution of job {JobName} still running; skipping this interval.", schedule.JobName);
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            if (scope.ServiceProvider.GetService(schedule.JobType) is not IDataSyncJob job)
            {
                _logger.LogWarning("Unable to resolve data sync job instance for {JobName}", schedule.JobName);
                return;
            }

            _logger.LogInformation("Executing data sync job {JobName}", schedule.JobName);
            await job.ExecuteAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Data sync job {JobName} failed.", schedule.JobName);
        }
        finally
        {
            schedule.Gate.Release();
        }
    }
}
