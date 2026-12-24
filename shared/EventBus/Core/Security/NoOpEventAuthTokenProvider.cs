using EventBus.Abstractions;

namespace EventBus.Core.Security;

internal sealed class NoOpEventAuthTokenProvider : IEventAuthTokenProvider
{
    public Task<string?> GetTokenAsync(EventAuthContext context, CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);
}
