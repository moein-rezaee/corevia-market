using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Tests;

public sealed class DidarSyncOutboxHostedServiceTests
{
    [Fact]
    public async Task ExecuteAsync_RetriesFailedProductWithoutCompletedInitialSyncMarker()
    {
        var failedHistory = new ProductSyncHistory
        {
            ProviderProductId = "catalog-1",
            ProviderProductCode = "sku-1",
            ProductTitle = "Failed product",
            Status = ProductSyncStatus.Failed,
            StockQuantity = 5,
            RegularPrice = 1000,
            Attempt = 1,
            MaxAttempts = 3,
            RequestPayload = """
            {
              "Product": {
                "Code": "sku-1",
                "Title": "Failed product",
                "Unit": "عدد",
                "UnitPrice": 1000,
                "Description": "From failed payload",
                "IsActive": true
              }
            }
            """
        };

        var history = new FakeProductSyncHistoryRepository(hasCompletedInitialSync: false, failedHistory);
        var outbox = new FakeSyncOutboxRepository();
        var orchestrator = new FakeProductSyncOrchestrator();

        var services = new ServiceCollection()
            .AddSingleton<IProductSyncHistoryRepository>(history)
            .AddSingleton<ISyncOutboxRepository>(outbox)
            .AddSingleton<IDidarProductSyncOrchestrator>(orchestrator)
            .BuildServiceProvider();

        var hostedService = new DidarSyncOutboxHostedService(
            services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new DidarSyncOptions
            {
                Jobs = new DidarSyncJobOptions
                {
                    EnableOrderSyncJob = true
                },
                ProductSync = new DidarProductSyncOptions
                {
                    RetryCount = 3
                },
                Outbox = new DidarOutboxOptions
                {
                    Enabled = true,
                    PollIntervalSeconds = 1,
                    MaxItemsPerCycle = 10,
                    LockSeconds = 30,
                    BaseDelaySeconds = 1,
                    MaxDelayMinutes = 1
                }
            }),
            NullLogger<DidarSyncOutboxHostedService>.Instance);

        await hostedService.StartAsync(CancellationToken.None);
        await WaitUntilAsync(() => orchestrator.SyncSingleCallCount > 0);
        await hostedService.StopAsync(CancellationToken.None);

        Assert.Equal(1, orchestrator.SyncSingleByCodeCallCount);
        Assert.Equal(1, orchestrator.SyncSingleCallCount);
        Assert.NotNull(orchestrator.LastInput);
        Assert.Equal("sku-1", orchestrator.LastInput.Code);
        Assert.Equal("Failed product", orchestrator.LastInput.Title);
        Assert.Equal("From failed payload", orchestrator.LastInput.Description);
        Assert.Equal(5, orchestrator.LastInput.StockQuantity);
        Assert.Equal(1000, orchestrator.LastInput.RegularPrice);
        Assert.Equal(SyncOutboxStatus.Succeeded, outbox.Item.Status);
        Assert.Equal(1, outbox.EnqueueCallCount);
        Assert.Equal(0, history.HasCompletedInitialSyncCallCount);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!condition())
        {
            if (timeout.IsCancellationRequested)
            {
                throw new TimeoutException("Condition was not met before timeout.");
            }

            await Task.Delay(20, timeout.Token);
        }
    }

    private sealed class FakeProductSyncHistoryRepository(bool hasCompletedInitialSync, ProductSyncHistory failedHistory) : IProductSyncHistoryRepository
    {
        public int HasCompletedInitialSyncCallCount { get; private set; }

        public Task<ProductSyncHistory> AddAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default) =>
            Task.FromResult(entry);

        public Task<ProductSyncHistory> UpdateAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default) =>
            Task.FromResult(entry);

        public Task<ProductSyncHistory?> GetLatestByProviderProductCodeAsync(string providerProductCode, CancellationToken cancellationToken = default) =>
            Task.FromResult<ProductSyncHistory?>(failedHistory);

        public Task<IReadOnlyList<ProductSyncHistory>> GetLatestFailedReplayCandidatesAsync(int limit = 100, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ProductSyncHistory>>([failedHistory]);

        public Task<bool> HasCompletedInitialSyncAsync(CancellationToken cancellationToken = default)
        {
            HasCompletedInitialSyncCallCount++;
            return Task.FromResult(hasCompletedInitialSync);
        }

        public Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);
    }

    private sealed class FakeSyncOutboxRepository : ISyncOutboxRepository
    {
        public SyncOutbox Item { get; private set; } = new()
        {
            Type = SyncOutboxType.ProductSyncByCode,
            Key = "sku-1",
            Source = "ProductSyncHistory:test"
        };

        public int EnqueueCallCount { get; private set; }

        public Task EnqueueAsync(SyncOutboxType type, string key, string source, DateTimeOffset nextAttemptAt, CancellationToken cancellationToken = default)
        {
            EnqueueCallCount++;
            Item = Item with
            {
                Type = type,
                Key = key,
                Source = source,
                Status = SyncOutboxStatus.Pending,
                NextAttemptAt = nextAttemptAt
            };
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<SyncOutbox>> GetPageAsync(int maxItems, SyncOutboxStatus? status = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SyncOutbox>>([Item]);

        public Task<IReadOnlyList<SyncOutbox>> GetDueAsync(int maxItems, DateTimeOffset now, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SyncOutbox>>(Item.Status is SyncOutboxStatus.Pending or SyncOutboxStatus.Failed && Item.NextAttemptAt <= now
                ? [Item]
                : []);

        public Task<bool> TryAcquireAsync(Guid id, string lockOwner, DateTimeOffset now, DateTimeOffset lockedUntil, CancellationToken cancellationToken = default)
        {
            Item = Item with
            {
                Status = SyncOutboxStatus.Processing,
                LockOwner = lockOwner,
                LockedUntil = lockedUntil,
                LastAttemptAt = now
            };
            return Task.FromResult(true);
        }

        public Task MarkSucceededAsync(Guid id, DateTimeOffset completedAt, CancellationToken cancellationToken = default)
        {
            Item = Item with
            {
                Status = SyncOutboxStatus.Succeeded,
                CompletedAt = completedAt,
                LockOwner = null,
                LockedUntil = null
            };
            return Task.CompletedTask;
        }

        public Task MarkFailedAsync(Guid id, DateTimeOffset now, DateTimeOffset nextAttemptAt, string errorMessage, string? stackTrace, CancellationToken cancellationToken = default)
        {
            Item = Item with
            {
                Status = SyncOutboxStatus.Failed,
                Attempt = Item.Attempt + 1,
                LastAttemptAt = now,
                NextAttemptAt = nextAttemptAt,
                LastErrorMessage = errorMessage,
                LastErrorStackTrace = stackTrace,
                LockOwner = null,
                LockedUntil = null
            };
            return Task.CompletedTask;
        }

        public Task<bool> RetryAsync(Guid id, DateTimeOffset nextAttemptAt, string source, CancellationToken cancellationToken = default)
        {
            Item = Item with
            {
                Status = SyncOutboxStatus.Pending,
                Source = source,
                NextAttemptAt = nextAttemptAt
            };
            return Task.FromResult(true);
        }
    }

    private sealed class FakeProductSyncOrchestrator : IDidarProductSyncOrchestrator
    {
        public int SyncSingleByCodeCallCount { get; private set; }
        public int SyncSingleCallCount { get; private set; }
        public DidarProductSyncInput? LastInput { get; private set; }

        public Task<ProductSyncRunResult> SyncActiveSnapshotAsync(string source = "ManualRun", CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ProductSyncRunResult> SyncBatchAsync(
            IReadOnlyList<DidarProductSyncInput> products,
            bool isInitialSync,
            Guid batchId,
            string source,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ProductSyncItemResult> SyncSingleAsync(
            DidarProductSyncInput product,
            string source,
            bool isInitialSync = false,
            Guid? batchId = null,
            CancellationToken cancellationToken = default)
        {
            SyncSingleCallCount++;
            LastInput = product;
            return Task.FromResult(new ProductSyncItemResult(product.Code, "didar-1", nameof(ProductSyncStatus.Updated), null));
        }

        public Task<ProductSyncItemResult?> SyncSingleByCodeAsync(string code, string source, CancellationToken cancellationToken = default)
        {
            SyncSingleByCodeCallCount++;
            return Task.FromResult<ProductSyncItemResult?>(null);
        }
    }
}
