using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.SyncJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Tests;

public sealed class DidarInitialProductSyncJobTests
{
    [Fact]
    public async Task ExecuteAsync_WhenStartupInitialSyncDisabled_DoesNotRunSnapshotSync()
    {
        var runner = new FakeProductSnapshotSyncRunner();
        var history = new FakeProductSyncHistoryRepository(hasCompletedInitialSync: false);
        var job = CreateJob(runner, history, enableInitialSync: false, catalogEnabled: true);

        await job.ExecuteAsync(CancellationToken.None);

        Assert.Equal(0, runner.CallCount);
        Assert.Equal(0, history.HasCompletedInitialSyncCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenSepidarDisabled_DoesNotRunSnapshotSync()
    {
        var runner = new FakeProductSnapshotSyncRunner();
        var history = new FakeProductSyncHistoryRepository(hasCompletedInitialSync: false);
        var job = CreateJob(runner, history, enableInitialSync: true, catalogEnabled: false);

        await job.ExecuteAsync(CancellationToken.None);

        Assert.Equal(0, runner.CallCount);
        Assert.Equal(0, history.HasCompletedInitialSyncCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialSyncAlreadyCompleted_DoesNotRunSnapshotSync()
    {
        var runner = new FakeProductSnapshotSyncRunner();
        var history = new FakeProductSyncHistoryRepository(hasCompletedInitialSync: true);
        var job = CreateJob(runner, history, enableInitialSync: true, catalogEnabled: true);

        await job.ExecuteAsync(CancellationToken.None);

        Assert.Equal(0, runner.CallCount);
        Assert.Equal(1, history.HasCompletedInitialSyncCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenEnabledAndNoCompletedMarker_RunsStartupSnapshotSync()
    {
        var runner = new FakeProductSnapshotSyncRunner();
        var history = new FakeProductSyncHistoryRepository(hasCompletedInitialSync: false);
        var job = CreateJob(runner, history, enableInitialSync: true, catalogEnabled: true);

        await job.ExecuteAsync(CancellationToken.None);

        Assert.Equal(1, runner.CallCount);
        Assert.Equal("StartupInitialProductSync", runner.LastSource);
        Assert.Equal(1, history.HasCompletedInitialSyncCallCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialProductSyncHasFailures_Throws()
    {
        var runner = new FakeProductSnapshotSyncRunner(failed: 1);
        var history = new FakeProductSyncHistoryRepository(hasCompletedInitialSync: false);
        var job = CreateJob(runner, history, enableInitialSync: true, catalogEnabled: true);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            job.ExecuteAsync(CancellationToken.None));

        Assert.Contains("failed product", exception.Message);
    }

    private static DidarInitialProductSyncJob CreateJob(
        FakeProductSnapshotSyncRunner runner,
        FakeProductSyncHistoryRepository history,
        bool enableInitialSync,
        bool catalogEnabled)
    {
        var syncOptions = Options.Create(new DidarSyncOptions
        {
            Jobs = new DidarSyncJobOptions
            {
                EnableInitialProductSyncOnStartup = enableInitialSync
            }
        });

        var catalogOptions = Options.Create(new CatalogSyncOptions
        {
            Enabled = catalogEnabled
        });

        return new DidarInitialProductSyncJob(
            runner,
            history,
            syncOptions,
            catalogOptions,
            NullLogger<DidarInitialProductSyncJob>.Instance);
    }

    private sealed class FakeProductSnapshotSyncRunner(int failed = 0) : IProductSnapshotSyncRunner
    {
        public int CallCount { get; private set; }
        public string? LastSource { get; private set; }

        public Task<ProductSyncRunResult> RunOnceAsync(string source, CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastSource = source;
            return Task.FromResult(new ProductSyncRunResult(Guid.NewGuid(), 1, 2, failed, 4, 10));
        }
    }

    private sealed class FakeProductSyncHistoryRepository(bool hasCompletedInitialSync) : IProductSyncHistoryRepository
    {
        public int HasCompletedInitialSyncCallCount { get; private set; }

        public Task<ProductSyncHistory> AddAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ProductSyncHistory> UpdateAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ProductSyncHistory?> GetLatestByProviderProductCodeAsync(string providerProductCode, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ProductSyncHistory>> GetLatestFailedReplayCandidatesAsync(int limit = 100, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> HasCompletedInitialSyncAsync(CancellationToken cancellationToken = default)
        {
            HasCompletedInitialSyncCallCount++;
            return Task.FromResult(hasCompletedInitialSync);
        }

        public Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
