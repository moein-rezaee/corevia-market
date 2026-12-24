using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using EventBus.Abstractions;
using ServiceAuthExtension.Abstractions;
using ServiceAuthExtension.Core.EventAuth;
using ServiceAuthExtension.Core;
using ServiceAuthExtension.Core.Options;

namespace ServiceAuthExtension;

public static class DependencyInjection
{
    /// <summary>
    /// Adds M2M (Machine-to-Machine) authentication services.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddServiceAuthExtension(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind options from appsettings (ServiceAuth section)
        services.AddOptions<ServiceAuthOptions>()
            .Bind(configuration.GetSection("ServiceAuth"))
            .PostConfigure(options =>
            {
                // Identity base URL can be configured directly or resolved through service discovery.
                var identityUrl = FirstNonEmpty(
                    configuration["ServiceAuth:IdentityBaseUrl"],
                    configuration["IDENTITY_BASE_URL"],
                    Environment.GetEnvironmentVariable("IDENTITY_BASE_URL"));
                if (!string.IsNullOrWhiteSpace(identityUrl))
                {
                    options.IdentityBaseUrl = identityUrl;
                }

                var identityDiscoveryServiceNames = FirstNonEmpty(
                    configuration["ServiceDiscovery:Services:Identity:ServiceNames"],
                    configuration["ServiceDiscovery:Services:Identity:ServiceName"],
                    configuration["ServiceAuth:IdentityDiscoveryServiceNames"]);
                if (!string.IsNullOrWhiteSpace(identityDiscoveryServiceNames))
                {
                    options.IdentityDiscoveryServiceNames = identityDiscoveryServiceNames;
                }

                var identityScheme = FirstNonEmpty(
                    configuration["ServiceDiscovery:Services:Identity:Scheme"],
                    configuration["ServiceAuth:IdentityScheme"]);
                if (!string.IsNullOrWhiteSpace(identityScheme))
                {
                    options.IdentityScheme = identityScheme;
                }

                var clientId = FirstNonEmpty(
                    configuration["SERVICE_AUTH_CLIENT_ID"],
                    configuration["EVENT_AUTH_CLIENT_ID"],
                    configuration["ServiceAuth:ClientId"],
                    Environment.GetEnvironmentVariable("SERVICE_AUTH_CLIENT_ID"),
                    Environment.GetEnvironmentVariable("EVENT_AUTH_CLIENT_ID"));
                if (!string.IsNullOrWhiteSpace(clientId))
                {
                    options.ClientId = clientId;
                }

                var clientSecret = FirstNonEmpty(
                    configuration["SERVICE_AUTH_CLIENT_SECRET"],
                    configuration["EVENT_AUTH_CLIENT_SECRET"],
                    configuration["ServiceAuth:ClientSecret"],
                    Environment.GetEnvironmentVariable("SERVICE_AUTH_CLIENT_SECRET"),
                    Environment.GetEnvironmentVariable("EVENT_AUTH_CLIENT_SECRET"));
                if (!string.IsNullOrWhiteSpace(clientSecret))
                {
                    options.ClientSecret = clientSecret;
                }

                var scope = FirstNonEmpty(
                    configuration["EVENT_AUTH_SCOPE"],
                    configuration["ServiceAuth:Scope"]);
                if (!string.IsNullOrWhiteSpace(scope))
                {
                    options.Scope = scope;
                }

                var tokenEndpoint = FirstNonEmpty(
                    configuration["EVENT_AUTH_TOKEN_ENDPOINT"],
                    configuration["ServiceAuth:TokenEndpoint"]);
                if (!string.IsNullOrWhiteSpace(tokenEndpoint))
                {
                    options.TokenEndpoint = tokenEndpoint;
                }

                var introspectionEndpoint = FirstNonEmpty(
                    configuration["EVENT_AUTH_INTROSPECTION_ENDPOINT"],
                    configuration["ServiceAuth:IntrospectionEndpoint"]);
                if (!string.IsNullOrWhiteSpace(introspectionEndpoint))
                {
                    options.IntrospectionEndpoint = introspectionEndpoint;
                }

                var requiredScope = FirstNonEmpty(
                    configuration["EVENT_AUTH_REQUIRED_SCOPE"],
                    configuration["ServiceAuth:EventAuthRequiredScope"]);
                if (!string.IsNullOrWhiteSpace(requiredScope))
                {
                    options.EventAuthRequiredScope = requiredScope;
                }

                var allowedSource = FirstNonEmpty(
                    configuration["EVENT_AUTH_ALLOWED_SOURCE_SERVICE"],
                    configuration["ServiceAuth:EventAuthAllowedSourceService"]);
                if (!string.IsNullOrWhiteSpace(allowedSource))
                {
                    options.EventAuthAllowedSourceService = allowedSource;
                }

                var allowedSubject = FirstNonEmpty(
                    configuration["EVENT_AUTH_ALLOWED_SUBJECT"],
                    configuration["ServiceAuth:EventAuthAllowedSubject"]);
                if (!string.IsNullOrWhiteSpace(allowedSubject))
                {
                    options.EventAuthAllowedSubject = allowedSubject;
                }

                if (bool.TryParse(configuration["EVENT_AUTH_ENABLED"] ?? configuration["ServiceAuth:EventAuthEnabled"], out var eventAuthEnabled))
                {
                    options.EventAuthEnabled = eventAuthEnabled;
                }
            })
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.IdentityBaseUrl) || !string.IsNullOrWhiteSpace(o.IdentityDiscoveryServiceNames),
                "Identity endpoint config is required: set ServiceDiscovery:Services:Identity:ServiceNames or ServiceAuth:IdentityBaseUrl (or IDENTITY_BASE_URL)")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ClientId), "ServiceAuth:ClientId or SERVICE_AUTH_CLIENT_ID is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ClientSecret), "ServiceAuth:ClientSecret or SERVICE_AUTH_CLIENT_SECRET is required");

        // Add memory cache for token caching
        services.AddMemoryCache();

        // Register the token provider
        services.AddHttpClient<IServiceTokenProvider, ServiceTokenProvider>();
        services.AddTransient<IdentityEndpointResolver>();

        // Register the delegating handler (transient, as each HttpClient instance needs its own)
        services.AddTransient<ServiceAuthHandler>();

        return services;
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>
    /// Adds M2M authentication handler to an HttpClient builder.
    /// Call this on services that need to call other authenticated services.
    /// </summary>
    /// <param name="builder">HttpClient builder</param>
    /// <returns>HttpClient builder for chaining</returns>
    public static IHttpClientBuilder AddServiceAuth(this IHttpClientBuilder builder)
    {
        return builder.AddHttpMessageHandler<ServiceAuthHandler>();
    }

    /// <summary>
    /// Registers ServiceAuth-based EventBus token provider and validator.
    /// </summary>
    public static IServiceCollection AddServiceEventAuth(this IServiceCollection services)
    {
        services.TryAddSingleton<IEventAuthTokenProvider, ServiceEventAuthTokenProvider>();
        services.TryAddSingleton<IEventAuthTokenValidator, ServiceEventAuthTokenValidator>();
        return services;
    }
}
