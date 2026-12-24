namespace ServiceAuthExtension.Abstractions;

/// <summary>
/// Service for acquiring M2M (Machine-to-Machine) access tokens for service-to-service communication.
/// </summary>
public interface IServiceTokenProvider
{
    /// <summary>
    /// Gets an access token for the configured M2M client.
    /// Tokens are cached until near expiry.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>JWT access token</returns>
    Task<string> GetTokenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an access token for the configured M2M client with an explicit scope.
    /// </summary>
    /// <param name="scope">Optional scope override for token acquisition.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>JWT access token.</returns>
    Task<string> GetTokenAsync(string? scope, CancellationToken cancellationToken = default);
}
