using Microsoft.Extensions.Options;
using PushNotificationExtension.Abstractions;

namespace PushNotificationExtension.Core;

/// <summary>
/// Factory for creating push notification service instances
/// </summary>
public class PushNotificationServiceFactory : IPushNotificationServiceFactory
{
    private readonly PushNotificationOptions _options;
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, IPushNotificationService> _services;

    public PushNotificationServiceFactory(
        IOptions<PushNotificationOptions> options,
        IEnumerable<IPushNotificationService> services)
    {
        _options = options.Value;
        _services = services.ToDictionary(s => s.ProviderName, StringComparer.OrdinalIgnoreCase);
        _serviceProvider = null!; // Not needed for current implementation
    }

    public IPushNotificationService GetDefault(string? tenantId = null)
    {
        var defaultProvider = _options.DefaultProvider;
        
        if (_services.TryGetValue(defaultProvider, out var service))
        {
            return service;
        }
        
        if (_services.Count == 0)
        {
            throw new InvalidOperationException(
                "No push notification providers are registered. " +
                "Ensure at least one provider (e.g., WebPush) is configured with valid VAPID keys.");
        }
        
        throw new InvalidOperationException(
            $"Default push notification provider '{defaultProvider}' is not available. " +
            $"Available providers: {string.Join(", ", _services.Keys)}");
    }

    public IPushNotificationService Get(string providerName, string? tenantId = null)
    {
        if (_services.TryGetValue(providerName, out var service))
        {
            return service;
        }
        
        throw new InvalidOperationException(
            $"Push notification provider '{providerName}' is not available. " +
            $"Available providers: {string.Join(", ", _services.Keys)}");
    }

    public IEnumerable<IPushNotificationService> GetAll() => _services.Values;

    public bool IsProviderAvailable(string providerName) 
        => _services.ContainsKey(providerName);

    public IEnumerable<string> GetProviderNames() => _services.Keys;
}
