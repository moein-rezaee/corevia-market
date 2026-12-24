using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using DidarSyncService.Infrastructure.SyncJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DidarSyncService.Infrastructure.Tests;

public sealed class DidarOrderSyncOrchestratorTests
{
    [Fact]
    public async Task SyncPendingOrdersAsync_WithDefaultOptions_DoesNotWaitForInitialProductSync()
    {
        var source = new FakeOrderSource();
        var history = new FakeOrderSyncHistoryRepository();
        var productHistory = new CountingProductSyncHistoryRepository(hasCompletedInitialSync: false);
        var orchestrator = new DidarOrderSyncOrchestrator(
            source,
            new FakeOrderDispatcher(failedOrderIds: []),
            history,
            productHistory,
            Options.Create(new DidarSyncOptions()),
            NullLogger<DidarOrderSyncOrchestrator>.Instance);

        var result = await orchestrator.SyncPendingOrdersAsync(CancellationToken.None);

        Assert.Equal(0, result.Processed);
        Assert.Equal(0, productHistory.HasCompletedInitialSyncCallCount);
        Assert.Equal(1, source.FetchOrdersCallCount);
    }

    [Fact]
    public async Task SyncBatchAsync_advances_cursor_only_for_successful_or_skipped_orders()
    {
        var source = new FakeOrderSource();
        var history = new FakeOrderSyncHistoryRepository();
        var dispatcher = new FakeOrderDispatcher(failedOrderIds: ["failed-invoice"]);
        var orchestrator = new DidarOrderSyncOrchestrator(
            source,
            dispatcher,
            history,
            new CompletedProductSyncHistoryRepository(),
            Options.Create(new DidarSyncOptions
            {
                OrderSync = new DidarOrderSyncOptions
                {
                    RequireActiveProductSnapshot = false,
                    RetryCount = 3
                }
            }),
            NullLogger<DidarOrderSyncOrchestrator>.Instance);

        var result = await orchestrator.SyncBatchAsync(
            [
                CreateOrder("successful-invoice", "2026-05-28T10:00:00Z"),
                CreateOrder("failed-invoice", "2026-05-28T12:00:00Z")
            ],
            Guid.NewGuid(),
            "UnitTest",
            CancellationToken.None);

        Assert.Equal(1, result.Success);
        Assert.Equal(1, result.Failed);
        Assert.Equal(["successful-invoice"], source.AdvancedOrderIds);
    }

    private static DidarOrderSyncInput CreateOrder(string id, string updatedAt) => new()
    {
        DidarOrderId = id,
        DidarInvoiceId = id,
        Status = "Approved",
        CreatedAt = DateTimeOffset.Parse("2026-05-28T09:00:00Z"),
        UpdatedAt = DateTimeOffset.Parse(updatedAt),
        Customer = new DidarOrderCustomerInput
        {
            Mobile = "09120000000"
        },
        Items =
        [
            new DidarOrderLineInput
            {
                Sku = "SKU-1",
                Quantity = 1,
                UnitPrice = 100
            }
        ]
    };

    private sealed class FakeOrderSource : IDidarOrderSource
    {
        public List<string> AdvancedOrderIds { get; } = [];
        public int FetchOrdersCallCount { get; private set; }

        public Task<IReadOnlyList<DidarOrderSyncInput>> FetchOrdersAsync(
            DateTimeOffset? changedAfter,
            IReadOnlyCollection<string>? statuses,
            int? maxItems = null,
            CancellationToken cancellationToken = default)
        {
            FetchOrdersCallCount++;
            return Task.FromResult<IReadOnlyList<DidarOrderSyncInput>>(Array.Empty<DidarOrderSyncInput>());
        }

        public Task<IReadOnlyList<DidarOrderSyncInput>> FetchOrdersByIdsAsync(
            IReadOnlyCollection<string> ids,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<DidarOrderSyncInput>>(Array.Empty<DidarOrderSyncInput>());
        }

        public Task AdvanceProcessedCursorAsync(
            IReadOnlyCollection<DidarOrderSyncInput> processedOrders,
            CancellationToken cancellationToken = default)
        {
            AdvancedOrderIds.AddRange(processedOrders.Select(o => o.DidarOrderId));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeOrderDispatcher(IReadOnlyCollection<string> failedOrderIds) : ISepidarOrderDispatcher
    {
        public Task<SepidarOrderDispatchResult> CreateOrderAsync(
            DidarOrderSyncInput input,
            CancellationToken cancellationToken = default)
        {
            if (failedOrderIds.Contains(input.DidarOrderId, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Dispatch failed.");
            }

            return Task.FromResult(new SepidarOrderDispatchResult(
                $"sepidar-{input.DidarOrderId}",
                SepidarInvoiceId: null,
                SepidarCustomerId: string.Empty,
                CustomerCreated: false,
                RequestPayload: "{}",
                ResponsePayload: "{}"));
        }
    }

    private sealed class FakeOrderSyncHistoryRepository : IOrderSyncHistoryRepository
    {
        private readonly List<OrderSyncHistory> _entries = [];

        public Task<OrderSyncHistory> AddAsync(OrderSyncHistory entry, CancellationToken cancellationToken = default)
        {
            _entries.Add(entry);
            return Task.FromResult(entry);
        }

        public Task<OrderSyncHistory> UpdateAsync(OrderSyncHistory entry, CancellationToken cancellationToken = default)
        {
            var index = _entries.FindIndex(h => h.Id == entry.Id);
            if (index >= 0)
            {
                _entries[index] = entry;
            }
            else
            {
                _entries.Add(entry);
            }

            return Task.FromResult(entry);
        }

        public Task<bool> HasBeenSyncedAsync(string didarOrderId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_entries.Any(h =>
                h.DidarOrderId == didarOrderId &&
                h.Status == OrderSyncStatus.Success));
        }

        public Task<OrderSyncHistory?> GetLatestByDidarOrderIdAsync(
            string didarOrderId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_entries
                .Where(h => h.DidarOrderId == didarOrderId)
                .OrderByDescending(h => h.CompletedAt ?? h.StartedAt)
                .FirstOrDefault());
        }

        public Task<IReadOnlyCollection<OrderSyncHistory>> GetRetryableAsync(
            int limit = 100,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyCollection<OrderSyncHistory>>(Array.Empty<OrderSyncHistory>());
        }

        public Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(0);
        }
    }

    private sealed class CountingProductSyncHistoryRepository(bool hasCompletedInitialSync) : IProductSyncHistoryRepository
    {
        public int HasCompletedInitialSyncCallCount { get; private set; }

        public Task<ProductSyncHistory> AddAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default) =>
            Task.FromResult(entry);

        public Task<ProductSyncHistory> UpdateAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default) =>
            Task.FromResult(entry);

        public Task<ProductSyncHistory?> GetLatestByProviderProductCodeAsync(
            string providerProductCode,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<ProductSyncHistory?>(null);

        public Task<IReadOnlyList<ProductSyncHistory>> GetLatestFailedReplayCandidatesAsync(
            int limit = 100,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ProductSyncHistory>>(Array.Empty<ProductSyncHistory>());

        public Task<bool> HasCompletedInitialSyncAsync(CancellationToken cancellationToken = default)
        {
            HasCompletedInitialSyncCallCount++;
            return Task.FromResult(hasCompletedInitialSync);
        }

        public Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);
    }

    private sealed class CompletedProductSyncHistoryRepository : IProductSyncHistoryRepository
    {
        public Task<ProductSyncHistory> AddAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default) =>
            Task.FromResult(entry);

        public Task<ProductSyncHistory> UpdateAsync(ProductSyncHistory entry, CancellationToken cancellationToken = default) =>
            Task.FromResult(entry);

        public Task<ProductSyncHistory?> GetLatestByProviderProductCodeAsync(
            string providerProductCode,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<ProductSyncHistory?>(null);

        public Task<IReadOnlyList<ProductSyncHistory>> GetLatestFailedReplayCandidatesAsync(
            int limit = 100,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ProductSyncHistory>>(Array.Empty<ProductSyncHistory>());

        public Task<bool> HasCompletedInitialSyncAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<int> DeleteOlderThanAsync(DateTimeOffset olderThan, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);
    }
}
