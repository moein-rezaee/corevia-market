using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Infrastructure.SyncJobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Tests;

public sealed class DidarProductSnapshotDailyHostedServiceTests
{
    [Fact]
    public async Task StartAsync_WhenScheduleDisabled_DoesNotRunSnapshotSync()
    {
        var runner = new FakeProductSnapshotSyncRunner();
        await using var provider = CreateProvider(runner);
        var service = CreateService(provider, runner, enableSchedule: false, catalogEnabled: true);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        Assert.Equal(0, runner.CallCount);
    }

    [Fact]
    public async Task StartAsync_WhenSepidarDisabled_DoesNotRunSnapshotSync()
    {
        var runner = new FakeProductSnapshotSyncRunner();
        await using var provider = CreateProvider(runner);
        var service = CreateService(provider, runner, enableSchedule: true, catalogEnabled: false);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        Assert.Equal(0, runner.CallCount);
    }

    [Fact]
    public async Task StartAsync_WhenRunAtIsInvalid_FailsFast()
    {
        var runner = new FakeProductSnapshotSyncRunner();
        await using var provider = CreateProvider(runner);
        var service = CreateService(
            provider,
            runner,
            enableSchedule: true,
            catalogEnabled: true,
            runAt: "25:99",
            timeZoneId: "UTC");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.StartAsync(CancellationToken.None));

        Assert.Contains("ProductSnapshotRunAtLocalTime", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_WhenScheduleEnabled_RunsSnapshotSyncAtConfiguredTime()
    {
        var runner = new FakeProductSnapshotSyncRunner();
        await using var provider = CreateProvider(runner);
        var runAt = DateTimeOffset.UtcNow.AddSeconds(2).ToString("HH:mm:ss");
        var service = CreateService(
            provider,
            runner,
            enableSchedule: true,
            catalogEnabled: true,
            runAt: runAt,
            timeZoneId: "UTC");

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));

        await service.StartAsync(timeout.Token);
        var completed = await Task.WhenAny(runner.FirstCall, Task.Delay(Timeout.InfiniteTimeSpan, timeout.Token));
        await service.StopAsync(CancellationToken.None);

        Assert.Same(runner.FirstCall, completed);
        Assert.Equal(1, runner.CallCount);
        Assert.Equal("DailyProductSnapshotSchedule", runner.LastSource);
    }

    private static ServiceProvider CreateProvider(FakeProductSnapshotSyncRunner runner)
    {
        return new ServiceCollection()
            .AddSingleton<IProductSnapshotSyncRunner>(runner)
            .BuildServiceProvider();
    }

    private static DidarProductSnapshotDailyHostedService CreateService(
        IServiceProvider provider,
        FakeProductSnapshotSyncRunner runner,
        bool enableSchedule,
        bool catalogEnabled,
        string runAt = "14:00",
        string timeZoneId = "UTC")
    {
        var syncOptions = Options.Create(new DidarSyncOptions
        {
            Jobs = new DidarSyncJobOptions
            {
                EnableProductSnapshotSchedule = enableSchedule,
                ProductSnapshotRunAtLocalTime = runAt,
                ProductSnapshotScheduleTimeZoneId = timeZoneId
            }
        });

        var catalogOptions = Options.Create(new CatalogSyncOptions
        {
            Enabled = catalogEnabled
        });

        return new DidarProductSnapshotDailyHostedService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            syncOptions,
            catalogOptions,
            NullLogger<DidarProductSnapshotDailyHostedService>.Instance);
    }

    private sealed class FakeProductSnapshotSyncRunner : IProductSnapshotSyncRunner
    {
        private readonly TaskCompletionSource _firstCall = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task FirstCall => _firstCall.Task;
        public int CallCount { get; private set; }
        public string? LastSource { get; private set; }

        public Task<ProductSyncRunResult> RunOnceAsync(string source, CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastSource = source;
            _firstCall.TrySetResult();
            return Task.FromResult(new ProductSyncRunResult(Guid.NewGuid(), 1, 2, 3, 4, 10));
        }
    }
}
