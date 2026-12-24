namespace EventBus.Abstractions;

public interface IEventAuthTokenProvider
{
    Task<string?> GetTokenAsync(EventAuthContext context, CancellationToken cancellationToken = default);
}
