namespace PushNotificationExtension.Abstractions;

/// <summary>
/// Factory for creating push notification service instances
/// Supports multiple providers and multi-tenant scenarios
/// </summary>
public interface IPushNotificationServiceFactory
{
    /// <summary>
    /// Get the default push notification service
    /// </summary>
    /// <param name="tenantId">Optional tenant ID for multi-tenant</param>
    IPushNotificationService GetDefault(string? tenantId = null);
    
    /// <summary>
    /// Get push notification service by provider name
    /// </summary>
    /// <param name="providerName">Provider name (e.g., "WebPush")</param>
    /// <param name="tenantId">Optional tenant ID for multi-tenant</param>
    IPushNotificationService Get(string providerName, string? tenantId = null);
    
    /// <summary>
    /// Get all available push notification services
    /// </summary>
    IEnumerable<IPushNotificationService> GetAll();
    
    /// <summary>
    /// Check if a provider is available
    /// </summary>
    bool IsProviderAvailable(string providerName);
    
    /// <summary>
    /// Get all registered provider names
    /// </summary>
    IEnumerable<string> GetProviderNames();
}
