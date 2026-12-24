using EventBus.Abstractions;

namespace EventBus.Core.Security;

internal sealed class NoOpEventAuthTokenValidator : IEventAuthTokenValidator
{
    public Task<EventAuthValidationResult> ValidateAsync(
        string token,
        EventAuthContext context,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new EventAuthValidationResult(true));
}
