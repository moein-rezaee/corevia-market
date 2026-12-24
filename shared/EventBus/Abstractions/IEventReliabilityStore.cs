namespace EventBus.Abstractions;

public interface IEventReliabilityStore
{
    Task<bool> TryBeginInboxAsync(string consumer, string eventId, TimeSpan ttl, CancellationToken cancellationToken = default);
    Task CompleteInboxAsync(string consumer, string eventId, TimeSpan ttl, CancellationToken cancellationToken = default);
    Task AbandonInboxAsync(string consumer, string eventId, CancellationToken cancellationToken = default);
    Task EnqueueOutboxAsync(EventOutboxMessage message, TimeSpan ttl, CancellationToken cancellationToken = default, TimeSpan? delay = null);
    Task<IReadOnlyList<EventOutboxMessage>> GetPendingOutboxAsync(int count, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task RescheduleOutboxAsync(EventOutboxMessage message, TimeSpan delay, CancellationToken cancellationToken = default);
    Task RemoveOutboxAsync(EventOutboxMessage message, CancellationToken cancellationToken = default);
    Task StoreReplyAsync(string correlationId, string payload, TimeSpan ttl, CancellationToken cancellationToken = default);
}
