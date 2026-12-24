using System.Net;
using System.Text.Json;
using DidarSyncService.Application.Contracts;
using DidarSyncService.Application.Options;
using DidarSyncService.Domain.Entities;
using DidarSyncService.Domain.Ports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.Outbox;

internal sealed class DidarSyncOutboxHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<DidarSyncOptions> syncOptions,
    ILogger<DidarSyncOutboxHostedService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly DidarSyncOptions _syncOptions = syncOptions.Value;
    private readonly ILogger<DidarSyncOutboxHostedService> _logger = logger;
    private readonly string _lockOwner = $"{Dns.GetHostName()}:{Guid.NewGuid():N}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_syncOptions.Outbox.Enabled)
        {
            _logger.LogInformation("DidarSync outbox is disabled.");
            return;
        }

        var pollInterval = TimeSpan.FromSeconds(Math.Clamp(_syncOptions.Outbox.PollIntervalSeconds, 1, 3600));
        _logger.LogInformation(
            "DidarSync outbox hosted service started. Poll={PollSeconds}s, Owner={Owner}",
            pollInterval.TotalSeconds,
            _lockOwner);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SeedFailedProductSyncAsync(stoppingToken).ConfigureAwait(false);
                await SeedRetryableOrderSyncAsync(stoppingToken).ConfigureAwait(false);
                await ProcessDueOutboxAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DidarSync outbox loop failure: {Message}", ex.Message);
            }

            await Task.Delay(pollInterval, stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task SeedFailedProductSyncAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var productHistory = scope.ServiceProvider.GetRequiredService<IProductSyncHistoryRepository>();
        var outbox = scope.ServiceProvider.GetRequiredService<ISyncOutboxRepository>();

        var limit = Math.Clamp(_syncOptions.Outbox.MaxItemsPerCycle, 1, 500);
        var retryCount = Math.Max(_syncOptions.ProductSync.RetryCount, 1);
        var candidates = await productHistory.GetLatestFailedReplayCandidatesAsync(limit, cancellationToken).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;

        foreach (var candidate in candidates.Where(h => h.Attempt < retryCount))
        {
            await outbox.EnqueueAsync(
                SyncOutboxType.ProductSyncByCode,
                candidate.ProviderProductCode,
                source: CreateProductHistorySource(candidate.Id),
                nextAttemptAt: now,
                cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task SeedRetryableOrderSyncAsync(CancellationToken cancellationToken)
    {
        if (_syncOptions.Jobs.EnableOrderSyncJob)
        {
            return;
        }

        if (!await HasCompletedInitialProductSyncAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var orderHistory = scope.ServiceProvider.GetRequiredService<IOrderSyncHistoryRepository>();
        var outbox = scope.ServiceProvider.GetRequiredService<ISyncOutboxRepository>();

        var limit = Math.Clamp(_syncOptions.Outbox.MaxItemsPerCycle, 1, 500);
        var retryCount = Math.Max(_syncOptions.OrderSync.RetryCount, 1);
        var candidates = await orderHistory.GetRetryableAsync(limit, cancellationToken).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;

        foreach (var candidate in candidates.Where(h => h.Attempt < retryCount))
        {
            await outbox.EnqueueAsync(
                SyncOutboxType.OrderSyncByDidarOrderId,
                candidate.DidarOrderId,
                source: CreateOrderHistorySource(candidate.Id),
                nextAttemptAt: now,
                cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ProcessDueOutboxAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var lockSeconds = Math.Clamp(_syncOptions.Outbox.LockSeconds, 10, 600);
        var lockedUntil = now.AddSeconds(lockSeconds);
        var maxItems = Math.Clamp(_syncOptions.Outbox.MaxItemsPerCycle, 1, 500);

        using var scope = _scopeFactory.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<ISyncOutboxRepository>();
        var due = await outbox.GetDueAsync(maxItems, now, cancellationToken).ConfigureAwait(false);
        if (due.Count == 0)
        {
            return;
        }

        foreach (var item in due)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (item.Type == SyncOutboxType.OrderSyncByDidarOrderId &&
                !await ShouldProcessOrdersAsync(cancellationToken).ConfigureAwait(false))
            {
                continue;
            }

            var acquired = await outbox.TryAcquireAsync(item.Id, _lockOwner, now, lockedUntil, cancellationToken).ConfigureAwait(false);
            if (!acquired)
            {
                continue;
            }

            try
            {
                var success = item.Type switch
                {
                    SyncOutboxType.ProductSyncByCode => await ProcessProductAsync(scope.ServiceProvider, item.Key, cancellationToken).ConfigureAwait(false),
                    SyncOutboxType.OrderSyncByDidarOrderId => await ProcessOrderAsync(scope.ServiceProvider, item.Key, cancellationToken).ConfigureAwait(false),
                    _ => throw new InvalidOperationException($"Unsupported outbox type: {item.Type}")
                };

                if (success)
                {
                    await outbox.MarkSucceededAsync(item.Id, DateTimeOffset.UtcNow, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                await MarkItemFailedAsync(outbox, item, "Outbox processing returned unsuccessful result.", null, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "DidarSync outbox item failed. Type={Type}, Key={Key}, Message={Message}", item.Type, item.Key, ex.Message);
                await MarkItemFailedAsync(outbox, item, ex.Message, ex.ToString(), cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<bool> ProcessProductAsync(IServiceProvider serviceProvider, string code, CancellationToken cancellationToken)
    {
        var history = serviceProvider.GetRequiredService<IProductSyncHistoryRepository>();
        var latest = await history.GetLatestByProviderProductCodeAsync(code, cancellationToken).ConfigureAwait(false);
        if (latest is not null && latest.Status != ProductSyncStatus.Failed)
        {
            return true;
        }

        var orchestrator = serviceProvider.GetRequiredService<IDidarProductSyncOrchestrator>();
        var result = await orchestrator.SyncSingleByCodeAsync(code, "Outbox", cancellationToken).ConfigureAwait(false);
        if (result is null && latest is not null && TryCreateProductInputFromHistory(latest, out var failedInput))
        {
            result = await orchestrator.SyncSingleAsync(
                failedInput,
                "Outbox",
                isInitialSync: false,
                batchId: Guid.NewGuid(),
                cancellationToken).ConfigureAwait(false);
        }

        return result is not null && result.Status != nameof(ProductSyncStatus.Failed);
    }

    private async Task<bool> ProcessOrderAsync(IServiceProvider serviceProvider, string didarOrderId, CancellationToken cancellationToken)
    {
        var history = serviceProvider.GetRequiredService<IOrderSyncHistoryRepository>();
        var latest = await history.GetLatestByDidarOrderIdAsync(didarOrderId, cancellationToken).ConfigureAwait(false);
        if (latest is not null &&
            latest.Status is not (OrderSyncStatus.Pending or OrderSyncStatus.Processing or OrderSyncStatus.Failed or OrderSyncStatus.NotMapped))
        {
            return true;
        }

        if (await history.HasBeenSyncedAsync(didarOrderId, cancellationToken).ConfigureAwait(false))
        {
            return true;
        }

        var orchestrator = serviceProvider.GetRequiredService<IDidarOrderSyncOrchestrator>();
        var result = await orchestrator.SyncOrderByDidarOrderIdAsync(didarOrderId, "Outbox", cancellationToken).ConfigureAwait(false);
        return result is not null && result.Status is not (nameof(OrderSyncStatus.Failed) or nameof(OrderSyncStatus.NotMapped));
    }

    private async Task<bool> HasCompletedInitialProductSyncAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var productHistory = scope.ServiceProvider.GetRequiredService<IProductSyncHistoryRepository>();
        return await productHistory.HasCompletedInitialSyncAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> ShouldProcessOrdersAsync(CancellationToken cancellationToken)
    {
        return !_syncOptions.Jobs.EnableOrderSyncJob &&
            await HasCompletedInitialProductSyncAsync(cancellationToken).ConfigureAwait(false);
    }

    private static bool TryCreateProductInputFromHistory(ProductSyncHistory history, out DidarProductSyncInput input)
    {
        input = new DidarProductSyncInput();
        if (string.IsNullOrWhiteSpace(history.ProviderProductCode) ||
            string.IsNullOrWhiteSpace(history.ProductTitle) ||
            history.RegularPrice is null ||
            history.StockQuantity is null)
        {
            return false;
        }

        var unitTitle = TryReadProductString(history.RequestPayload, "Unit");
        input = new DidarProductSyncInput
        {
            ProviderProductId = history.ProviderProductId,
            Code = history.ProviderProductCode,
            Title = history.ProductTitle,
            Description = TryReadProductString(history.RequestPayload, "Description"),
            IsActive = TryReadProductBoolean(history.RequestPayload, "IsActive") ?? true,
            StockQuantity = history.StockQuantity.Value,
            RegularPrice = history.RegularPrice.Value,
            UnitTitle = unitTitle,
            SnapshotId = history.SnapshotId
        };

        return true;
    }

    private static string? TryReadProductString(string? requestPayload, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(requestPayload))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(requestPayload);
            if (!TryResolveProductPayload(document.RootElement, out var product) ||
                !product.TryGetProperty(propertyName, out var value))
            {
                return null;
            }

            return value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : value.GetRawText();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool? TryReadProductBoolean(string? requestPayload, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(requestPayload))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(requestPayload);
            if (!TryResolveProductPayload(document.RootElement, out var product) ||
                !product.TryGetProperty(propertyName, out var value))
            {
                return null;
            }

            return value.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryResolveProductPayload(JsonElement root, out JsonElement product)
    {
        if (root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty("Product", out product) &&
            product.ValueKind == JsonValueKind.Object)
        {
            return true;
        }

        product = root;
        return root.ValueKind == JsonValueKind.Object;
    }

    private async Task MarkItemFailedAsync(
        ISyncOutboxRepository outbox,
        SyncOutbox item,
        string errorMessage,
        string? stackTrace,
        CancellationToken cancellationToken)
    {
        var next = ComputeNextAttemptAt(item.Attempt + 1);
        await outbox.MarkFailedAsync(
            item.Id,
            DateTimeOffset.UtcNow,
            next,
            errorMessage,
            stackTrace,
            cancellationToken).ConfigureAwait(false);
    }

    private DateTimeOffset ComputeNextAttemptAt(int attempt)
    {
        attempt = Math.Max(attempt, 1);
        var baseDelay = TimeSpan.FromSeconds(Math.Clamp(_syncOptions.Outbox.BaseDelaySeconds, 1, 3600));
        var maxDelay = TimeSpan.FromMinutes(Math.Clamp(_syncOptions.Outbox.MaxDelayMinutes, 1, 24 * 60));

        var exponent = Math.Min(attempt - 1, 16);
        var delaySeconds = baseDelay.TotalSeconds * Math.Pow(2, exponent);
        var delay = TimeSpan.FromSeconds(Math.Min(delaySeconds, maxDelay.TotalSeconds));
        var jitter = TimeSpan.FromMilliseconds((attempt * 137) % 1000);

        return DateTimeOffset.UtcNow.Add(delay).Add(jitter);
    }

    private static string CreateProductHistorySource(Guid historyId) => $"ProductSyncHistory:{historyId:N}";

    private static string CreateOrderHistorySource(Guid historyId) => $"OrderSyncHistory:{historyId:N}";
}
