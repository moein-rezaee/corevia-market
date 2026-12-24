namespace ServiceAuthExtension.Core.Options;

/// <summary>
/// Options for M2M (Machine-to-Machine) authentication.
/// </summary>
public class ServiceAuthOptions
{
    /// <summary>
    /// Base URL of the Identity Service (e.g., http://identity-service:5270)
    /// </summary>
    public string IdentityBaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Optional comma-separated identity discovery service names.
    /// </summary>
    public string? IdentityDiscoveryServiceNames { get; set; }

    /// <summary>
    /// Scheme to use when constructing identity base URL from discovery endpoint.
    /// </summary>
    public string IdentityScheme { get; set; } = "http";

    /// <summary>
    /// Client ID for this service (e.g., order-service)
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Client secret for this service
    /// </summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// Token endpoint path (default: /token)
    /// </summary>
    public string TokenEndpoint { get; set; } = "/token";

    /// <summary>
    /// Buffer time in seconds before token expiry to refresh (default: 60)
    /// </summary>
    public int TokenRefreshBufferSeconds { get; set; } = 60;

    /// <summary>
    /// HTTP timeout in seconds (default: 30)
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Optional default scope for token acquisition.
    /// </summary>
    public string? Scope { get; set; }

    /// <summary>
    /// Event auth introspection endpoint path or absolute URL.
    /// </summary>
    public string IntrospectionEndpoint { get; set; } = "/introspect";

    /// <summary>
    /// Enables event auth validation in extensions using ServiceAuth.
    /// </summary>
    public bool EventAuthEnabled { get; set; } = false;

    /// <summary>
    /// Required scope for consumed event auth token.
    /// </summary>
    public string EventAuthRequiredScope { get; set; } = "event.publish";

    /// <summary>
    /// Allowed source service for consumed events.
    /// </summary>
    public string? EventAuthAllowedSourceService { get; set; }

    /// <summary>
    /// Allowed subject (sub/client_id) for consumed events.
    /// </summary>
    public string? EventAuthAllowedSubject { get; set; }
}
