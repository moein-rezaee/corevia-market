using System.Text.Json;
using EventBus.Abstractions;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace EventBus.Core;

internal sealed class RedisEventReliabilityStore(IConnectionMultiplexer multiplexer, ILogger<RedisEventReliabilityStore> logger) : IEventReliabilityStore
{
    private const string Prefix = "corevia:eventbus:";
    private readonly IDatabase _db = multiplexer.GetDatabase();
    private readonly ILogger<RedisEventReliabilityStore> _logger = logger;

    public Task<bool> TryBeginInboxAsync(string consumer, string eventId, TimeSpan ttl, CancellationToken cancellationToken = default) =>
        _db.StringSetAsync(InboxKey(consumer, eventId), "processing",
            TimeSpan.FromMinutes(Math.Min(5, Math.Max(1, ttl.TotalMinutes))), When.NotExists);

    public Task CompleteInboxAsync(string consumer, string eventId, TimeSpan ttl, CancellationToken cancellationToken = default) =>
        _db.StringSetAsync(InboxKey(consumer, eventId), "completed", ttl);

    public Task AbandonInboxAsync(string consumer, string eventId, CancellationToken cancellationToken = default) =>
        _db.KeyDeleteAsync(InboxKey(consumer, eventId));

    public async Task EnqueueOutboxAsync(EventOutboxMessage message, TimeSpan ttl, CancellationToken cancellationToken = default, TimeSpan? delay = null)
    {
        var payload = JsonSerializer.Serialize(message);
        await _db.SortedSetAddAsync(OutboxKey, payload,
            DateTimeOffset.UtcNow.Add(delay ?? TimeSpan.Zero).ToUnixTimeMilliseconds()).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<EventOutboxMessage>> GetPendingOutboxAsync(int count, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var entries = await _db.SortedSetRangeByScoreAsync(OutboxKey, double.NegativeInfinity, now.ToUnixTimeMilliseconds(), Exclude.None, Order.Ascending, 0, count).ConfigureAwait(false);
        var result = new List<EventOutboxMessage>(entries.Length);
        foreach (var entry in entries)
        {
            try
            {
                var message = JsonSerializer.Deserialize<EventOutboxMessage>(entry!);
                if (message is null) continue;
                if (message.ExpiresAt <= now) await RemoveOutboxAsync(message).ConfigureAwait(false);
                else result.Add(message);
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Invalid EventBus outbox entry was ignored."); }
        }
        return result;
    }

    public async Task RescheduleOutboxAsync(EventOutboxMessage message, TimeSpan delay, CancellationToken cancellationToken = default)
    {
        await RemoveOutboxAsync(message).ConfigureAwait(false);
        var retry = message with { Attempts = message.Attempts + 1 };
        var payload = JsonSerializer.Serialize(retry);
        await _db.SortedSetAddAsync(OutboxKey, payload, DateTimeOffset.UtcNow.Add(delay).ToUnixTimeMilliseconds()).ConfigureAwait(false);
    }

    public Task RemoveOutboxAsync(EventOutboxMessage message, CancellationToken cancellationToken = default) =>
        _db.SortedSetRemoveAsync(OutboxKey, JsonSerializer.Serialize(message));

    public Task StoreReplyAsync(string correlationId, string payload, TimeSpan ttl, CancellationToken cancellationToken = default) =>
        _db.StringSetAsync($"{Prefix}reply:{correlationId}", payload, ttl);

    private static string InboxKey(string consumer, string eventId) => $"{Prefix}inbox:{consumer}:{eventId}";
    private const string OutboxKey = Prefix + "outbox";
}
