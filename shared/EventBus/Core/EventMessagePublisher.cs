using EventBus.Abstractions;
using EventBus.Core.Options;
using MessagingExtension.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventBus.Core;

public sealed class EventMessagePublisher(
    IMessagingProvider messaging,
    IEventAuthTokenProvider tokenProvider,
    IOptionsMonitor<EventBusOptions> options,
    EventBusCircuitBreaker circuitBreaker,
    ILogger<EventMessagePublisher> logger)
{
    public async Task<bool> PublishAsync(EventOutboxMessage message, CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var circuitKey = $"{message.Exchange}:{message.RoutingKey}";
        if (!circuitBreaker.TryEnter(circuitKey, settings, out var retryAfter))
        {
            logger.LogWarning("EventBus circuit is open for {CircuitKey}; deferring event {EventId} for {RetryAfterMs} ms.",
                circuitKey, message.EventId, retryAfter.TotalMilliseconds);
            return false;
        }
        for (var attempt = 0; attempt <= settings.MaxRetryCount; attempt++)
        {
            try
            {
                var token = string.Empty;
                if (settings.AuthEnabled)
                {
                    token = await tokenProvider.GetTokenAsync(
                        new EventAuthContext(message.EventType, message.SourceService, message.EventId, message.RoutingKey),
                        cancellationToken).ConfigureAwait(false) ?? string.Empty;
                    if (settings.RequireAuthToken && string.IsNullOrWhiteSpace(token))
                        throw new InvalidOperationException("EventBus authentication token was empty.");
                }

                var result = await messaging.PublishAsync(message.ToMessagingMessage(token), cancellationToken).ConfigureAwait(false);
                if (result.Success)
                {
                    circuitBreaker.RecordSuccess(circuitKey);
                    return true;
                }
            }
            catch (Exception ex) { logger.LogWarning(ex, "EventBus publish attempt {Attempt} failed for {EventId}.", attempt + 1, message.EventId); }
            circuitBreaker.RecordFailure(circuitKey, settings);
            if (attempt < settings.MaxRetryCount)
            {
                if (!circuitBreaker.TryEnter(circuitKey, settings, out _)) return false;
                await Task.Delay(EventBusRetryDelay.Calculate(settings, attempt + 1), cancellationToken).ConfigureAwait(false);
            }
        }
        return false;
    }
}
