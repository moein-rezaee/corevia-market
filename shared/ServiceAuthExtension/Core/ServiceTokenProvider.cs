using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceAuthExtension.Abstractions;
using ServiceAuthExtension.Core.Options;

namespace ServiceAuthExtension.Core;

/// <summary>
/// Implementation of IServiceTokenProvider that uses client_credentials grant.
/// </summary>
public class ServiceTokenProvider : IServiceTokenProvider
{
    private readonly HttpClient _httpClient;
    private readonly ServiceAuthOptions _options;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ServiceTokenProvider> _logger;
    private readonly IdentityEndpointResolver _identityEndpointResolver;
    private readonly string _cacheKey;

    public ServiceTokenProvider(
        HttpClient httpClient,
        IOptions<ServiceAuthOptions> options,
        IMemoryCache cache,
        ILogger<ServiceTokenProvider> logger,
        IdentityEndpointResolver identityEndpointResolver)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _cache = cache;
        _logger = logger;
        _identityEndpointResolver = identityEndpointResolver;
        _cacheKey = $"m2m_token_{_options.ClientId}";
    }

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        return await GetTokenAsync(_options.Scope, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> GetTokenAsync(string? scope, CancellationToken cancellationToken = default)
    {
        var normalizedScope = string.IsNullOrWhiteSpace(scope) ? string.Empty : scope.Trim();
        var scopedCacheKey = string.IsNullOrWhiteSpace(normalizedScope) ? _cacheKey : $"{_cacheKey}_{normalizedScope}";

        // Try to get from cache
        if (_cache.TryGetValue(scopedCacheKey, out string? cachedToken) && !string.IsNullOrEmpty(cachedToken))
        {
            _logger.LogDebug("Using cached M2M token for client {ClientId}", _options.ClientId);
            return cachedToken;
        }

        // Acquire new token
        _logger.LogDebug("Acquiring new M2M token for client {ClientId}", _options.ClientId);

        var tokenUrl = await BuildTokenUrlAsync(cancellationToken).ConfigureAwait(false);

        var payload = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret
        };

        if (!string.IsNullOrWhiteSpace(normalizedScope))
        {
            payload["scope"] = normalizedScope;
        }

        using var content = new FormUrlEncodedContent(payload);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.PostAsync(tokenUrl, content, cts.Token);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Timeout acquiring M2M token for client {ClientId}", _options.ClientId);
            throw new InvalidOperationException($"Timeout acquiring M2M token for client {_options.ClientId}");
        }

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Failed to acquire M2M token for client {ClientId}. Status: {Status}, Body: {Body}",
                _options.ClientId, response.StatusCode, errorBody);
            throw new InvalidOperationException($"Failed to acquire M2M token: {response.StatusCode}");
        }

        var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: cancellationToken);

        if (tokenResponse is null || string.IsNullOrEmpty(tokenResponse.AccessToken))
        {
            _logger.LogError("Invalid token response for client {ClientId}", _options.ClientId);
            throw new InvalidOperationException("Invalid token response from Identity Service");
        }

        // Log token details for debugging
        _logger.LogInformation("Token response for client {ClientId}: TokenType={TokenType}, ExpiresIn={ExpiresIn}s, Scope={Scope}",
            _options.ClientId, tokenResponse.TokenType, tokenResponse.ExpiresIn, tokenResponse.Scope ?? "null");

        // Cache the token with buffer time before expiry
        var cacheExpiry = TimeSpan.FromSeconds(tokenResponse.ExpiresIn - _options.TokenRefreshBufferSeconds);
        if (cacheExpiry < TimeSpan.FromSeconds(10))
        {
            cacheExpiry = TimeSpan.FromSeconds(10);
        }

        _cache.Set(scopedCacheKey, tokenResponse.AccessToken, cacheExpiry);
        _logger.LogInformation("Acquired M2M token for client {ClientId}, expires in {ExpiresIn}s, cached for {CacheExpiry}s",
            _options.ClientId, tokenResponse.ExpiresIn, cacheExpiry.TotalSeconds);

        return tokenResponse.AccessToken;
    }

    private async Task<string> BuildTokenUrlAsync(CancellationToken cancellationToken)
    {
        if (Uri.TryCreate(_options.TokenEndpoint, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            return absolute.ToString();
        }

        var identityBaseUrl = await _identityEndpointResolver.ResolveBaseUrlAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(identityBaseUrl))
        {
            throw new InvalidOperationException("Identity endpoint could not be resolved from ServiceAuth or ServiceDiscovery configuration.");
        }

        var tokenPath = _options.TokenEndpoint.StartsWith('/')
            ? _options.TokenEndpoint
            : $"/{_options.TokenEndpoint}";
        return $"{identityBaseUrl.TrimEnd('/')}{tokenPath}";
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("token_type")]
        public string TokenType { get; set; } = string.Empty;

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonPropertyName("scope")]
        public string? Scope { get; set; }
    }
}
