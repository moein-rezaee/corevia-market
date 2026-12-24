using EventBus.Abstractions;
using EventBus.Core.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventBus.Core;

internal sealed class EventBusOutboxHostedService(
    IEventReliabilityStore store,
    EventMessagePublisher publisher,
    IOptionsMonitor<EventBusOptions> options,
    ILogger<EventBusOutboxHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var settings = options.CurrentValue;
                if (settings.Enabled && settings.OutboxEnabled)
                {
                    var messages = await store.GetPendingOutboxAsync(settings.OutboxBatchSize, DateTimeOffset.UtcNow, stoppingToken).ConfigureAwait(false);
                    foreach (var message in messages)
                    {
                        var result = await publisher.PublishAsync(message, stoppingToken).ConfigureAwait(false);
                        if (result)
                            await store.RemoveOutboxAsync(message, stoppingToken).ConfigureAwait(false);
                        else
                        {
                            var delay = EventBusRetryDelay.Calculate(settings, message.Attempts + 1);
                            if (settings.CircuitBreakerEnabled)
                            {
                                delay = delay > TimeSpan.FromSeconds(Math.Max(1, settings.CircuitBreakerOpenSeconds))
                                    ? delay
                                    : TimeSpan.FromSeconds(Math.Max(1, settings.CircuitBreakerOpenSeconds));
                            }

                            await store.RescheduleOutboxAsync(message, delay, stoppingToken).ConfigureAwait(false);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "EventBus outbox processing failed."); }
            await Task.Delay(TimeSpan.FromSeconds(Math.Max(1, options.CurrentValue.OutboxPollSeconds)), stoppingToken).ConfigureAwait(false);
        }
    }
}
