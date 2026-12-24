using System.Net.Http.Json;
using System.Text.Json.Serialization;
using EventBus.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceAuthExtension.Core.Options;

namespace ServiceAuthExtension.Core.EventAuth;

internal sealed class ServiceEventAuthTokenValidator(
    IHttpClientFactory httpClientFactory,
    IOptions<ServiceAuthOptions> options,
    IdentityEndpointResolver identityEndpointResolver,
    ILogger<ServiceEventAuthTokenValidator> logger) : IEventAuthTokenValidator
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IOptions<ServiceAuthOptions> _options = options;
    private readonly IdentityEndpointResolver _identityEndpointResolver = identityEndpointResolver;
    private readonly ILogger<ServiceEventAuthTokenValidator> _logger = logger;

    public async Task<EventAuthValidationResult> ValidateAsync(string token, EventAuthContext context, CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        if (!options.EventAuthEnabled)
        {
            return new EventAuthValidationResult(true);
        }

        if (!string.IsNullOrWhiteSpace(options.EventAuthAllowedSourceService) &&
            !string.Equals(context.SourceService, options.EventAuthAllowedSourceService, StringComparison.OrdinalIgnoreCase))
        {
            return new EventAuthValidationResult(false, "Source service is not allowed.");
        }

        var endpoint = await BuildIntrospectionEndpointAsync(options, cancellationToken).ConfigureAwait(false);
        var client = _httpClientFactory.CreateClient();
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["token"] = token,
            ["token_type_hint"] = "access_token",
            ["client_id"] = options.ClientId,
            ["client_secret"] = options.ClientSecret
        });

        using var response = await client.PostAsync(endpoint, content, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Event token introspection failed with status {StatusCode}", (int)response.StatusCode);
            return new EventAuthValidationResult(false, "Introspection endpoint returned non-success status.");
        }

        var model = await response.Content.ReadFromJsonAsync<IntrospectResponse>(cancellationToken: cancellationToken).ConfigureAwait(false);
        if (model is null || !model.Active)
        {
            return new EventAuthValidationResult(false, "Token is inactive.");
        }

        if (!string.IsNullOrWhiteSpace(options.EventAuthAllowedSubject))
        {
            var allowed = options.EventAuthAllowedSubject;
            var matches = string.Equals(model.Sub, allowed, StringComparison.OrdinalIgnoreCase)
                || string.Equals(model.ClientId, allowed, StringComparison.OrdinalIgnoreCase);
            if (!matches)
            {
                return new EventAuthValidationResult(false, "Token subject is not allowed.");
            }
        }

        if (!string.IsNullOrWhiteSpace(options.EventAuthRequiredScope))
        {
            var scopes = (model.Scope ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (!scopes.Contains(options.EventAuthRequiredScope, StringComparer.OrdinalIgnoreCase))
            {
                return new EventAuthValidationResult(false, "Required scope is missing.");
            }
        }

        return new EventAuthValidationResult(true);
    }

    private async Task<string> BuildIntrospectionEndpointAsync(ServiceAuthOptions options, CancellationToken cancellationToken)
    {
        if (Uri.TryCreate(options.IntrospectionEndpoint, UriKind.Absolute, out var absolute))
        {
            if (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps)
            {
                return absolute.ToString();
            }

            if (!options.IntrospectionEndpoint.StartsWith("/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"ServiceAuth introspection endpoint scheme '{absolute.Scheme}' is not supported. Use an absolute http/https URL or a relative path.");
            }
        }

        var identityBaseUrl = await _identityEndpointResolver.ResolveBaseUrlAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(identityBaseUrl))
        {
            throw new InvalidOperationException("Identity introspection endpoint could not be resolved from ServiceAuth or ServiceDiscovery configuration.");
        }

        var endpointPath = options.IntrospectionEndpoint.StartsWith('/')
            ? options.IntrospectionEndpoint
            : $"/{options.IntrospectionEndpoint}";
        return $"{identityBaseUrl.TrimEnd('/')}{endpointPath}";
    }

    private sealed class IntrospectResponse
    {
        [JsonPropertyName("active")]
        public bool Active { get; set; }

        [JsonPropertyName("sub")]
        public string? Sub { get; set; }

        [JsonPropertyName("scope")]
        public string? Scope { get; set; }

        [JsonPropertyName("client_id")]
        public string? ClientId { get; set; }
    }
}
