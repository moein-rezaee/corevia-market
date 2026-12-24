using MessagingExtension.Core;

namespace EventBus.Abstractions;

public sealed record EventOutboxMessage(
    string Id,
    string EventId,
    string EventType,
    string SourceService,
    string Exchange,
    string RoutingKey,
    string Body,
    bool Persistent,
    IReadOnlyDictionary<string, string> Headers,
    DateTimeOffset ExpiresAt,
    int Attempts = 0)
{
    public MessagingMessage ToMessagingMessage(string? authToken = null)
    {
        var headers = Headers.ToDictionary(pair => pair.Key, pair => (object)pair.Value);
        if (!string.IsNullOrWhiteSpace(authToken)) headers["event-auth-token"] = authToken;
        return new MessagingMessage
        {
            MessageId = EventId,
            Exchange = Exchange,
            RoutingKey = RoutingKey,
            Body = Body,
            Persistent = Persistent,
            Headers = headers
        };
    }
}
