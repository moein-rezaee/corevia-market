namespace EventBus.Abstractions;

public interface IEventAuthTokenValidator
{
    Task<EventAuthValidationResult> ValidateAsync(
        string token,
        EventAuthContext context,
        CancellationToken cancellationToken = default);
}
