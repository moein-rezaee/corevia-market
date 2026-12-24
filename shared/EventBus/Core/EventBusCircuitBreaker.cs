namespace EventBus.Core;

using System.Collections.Concurrent;
using EventBus.Core.Options;
using Microsoft.Extensions.Logging;

public sealed class EventBusCircuitBreaker(ILogger<EventBusCircuitBreaker> logger)
{
    private readonly ConcurrentDictionary<string, CircuitState> _circuits = new(StringComparer.Ordinal);

    public bool TryEnter(string key, EventBusOptions options, out TimeSpan retryAfter)
    {
        if (!options.CircuitBreakerEnabled)
        {
            retryAfter = TimeSpan.Zero;
            return true;
        }

        var state = _circuits.GetOrAdd(key, static _ => new CircuitState());
        lock (state.Sync)
        {
            var now = DateTimeOffset.UtcNow;
            if (state.OpenUntil > now)
            {
                retryAfter = state.OpenUntil - now;
                return false;
            }

            if (state.OpenUntil != DateTimeOffset.MinValue && state.HalfOpenProbeInFlight)
            {
                retryAfter = TimeSpan.FromMilliseconds(Math.Max(1, options.RetryDelayMs));
                return false;
            }

            state.HalfOpenProbeInFlight = state.OpenUntil != DateTimeOffset.MinValue;
            retryAfter = TimeSpan.Zero;
            return true;
        }
    }

    public void RecordSuccess(string key)
    {
        if (!_circuits.TryGetValue(key, out var state)) return;
        lock (state.Sync)
        {
            state.Failures = 0;
            state.OpenUntil = DateTimeOffset.MinValue;
            state.HalfOpenProbeInFlight = false;
        }
    }

    public void RecordFailure(string key, EventBusOptions options)
    {
        if (!options.CircuitBreakerEnabled) return;

        var state = _circuits.GetOrAdd(key, static _ => new CircuitState());
        lock (state.Sync)
        {
            state.Failures++;
            state.HalfOpenProbeInFlight = false;
            var threshold = Math.Max(1, options.CircuitBreakerFailureThreshold);
            if (state.Failures < threshold) return;

            state.OpenUntil = DateTimeOffset.UtcNow.AddSeconds(Math.Max(1, options.CircuitBreakerOpenSeconds));
            logger.LogWarning(
                "EventBus circuit opened for {CircuitKey} after {FailureCount} consecutive failures. Open for {OpenSeconds} seconds.",
                key, state.Failures, Math.Max(1, options.CircuitBreakerOpenSeconds));
        }
    }

    private sealed class CircuitState
    {
        public object Sync { get; } = new();
        public int Failures { get; set; }
        public DateTimeOffset OpenUntil { get; set; } = DateTimeOffset.MinValue;
        public bool HalfOpenProbeInFlight { get; set; }
    }
}

internal static class EventBusRetryDelay
{
    public static TimeSpan Calculate(EventBusOptions options, int retryNumber)
    {
        var baseDelay = Math.Max(0, options.RetryDelayMs);
        var maxDelay = Math.Max(baseDelay, options.RetryMaxDelayMs);
        var exponent = Math.Max(0, retryNumber - 1);
        var multiplier = options.RetryExponentialBackoff ? Math.Pow(2, Math.Min(exponent, 20)) : retryNumber;
        var delayMs = Math.Min(maxDelay, baseDelay * multiplier);
        var jitter = Math.Max(0, options.RetryJitterMs);
        if (jitter > 0) delayMs += Random.Shared.Next(0, jitter + 1);
        return TimeSpan.FromMilliseconds(Math.Min(maxDelay + jitter, delayMs));
    }
}
