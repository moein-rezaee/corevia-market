using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PushNotificationExtension.Abstractions;
using PushNotificationExtension.Core;
using PushNotificationExtension.WebPush;

namespace PushNotificationExtension;

public static class DependencyInjection
{
    /// <summary>
    /// Add Push Notification Extension to services
    /// Reads configuration from environment variables:
    /// - VAPID_SUBJECT: mailto: URL or website URL
    /// - VAPID_PUBLIC_KEY: Base64 URL encoded public key
    /// - VAPID_PRIVATE_KEY: Base64 URL encoded private key
    /// </summary>
    public static IServiceCollection AddPushNotificationExtension(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Bind default options from appsettings.json
        var defaultOptions = new PushNotificationOptions();
        configuration.GetSection("PushNotification").Bind(defaultOptions);
        
        services.Configure<PushNotificationOptions>(opt =>
        {
            opt.DefaultProvider = configuration.GetValue<string>("PushNotification:DefaultProvider") 
                ?? defaultOptions.DefaultProvider;
            opt.DefaultIcon = configuration.GetValue<string>("PushNotification:DefaultIcon") 
                ?? defaultOptions.DefaultIcon;
            opt.DefaultBadge = configuration.GetValue<string>("PushNotification:DefaultBadge") 
                ?? defaultOptions.DefaultBadge;
            opt.DefaultTtl = configuration.GetValue<int?>("PushNotification:DefaultTtl") 
                ?? defaultOptions.DefaultTtl;
        });
        
        // WebPush configuration from environment variables
        var webPushOptions = new WebPushOptions
        {
            Subject = configuration["VAPID_SUBJECT"] ?? string.Empty,
            PublicKey = configuration["VAPID_PUBLIC_KEY"] ?? string.Empty,
            PrivateKey = configuration["VAPID_PRIVATE_KEY"] ?? string.Empty
        };
        
        // Validate WebPush configuration
        if (webPushOptions.IsConfigured)
        {
            services.Configure<WebPushOptions>(opt =>
            {
                opt.Subject = webPushOptions.Subject;
                opt.PublicKey = webPushOptions.PublicKey;
                opt.PrivateKey = webPushOptions.PrivateKey;
            });
            
            // Add HTTP client for WebPush
            services.AddHttpClient("WebPush");
            
            // Register WebPush service
            services.AddSingleton<IPushNotificationService, WebPushService>();
        }
        
        // Register factory
        services.AddSingleton<IPushNotificationServiceFactory, PushNotificationServiceFactory>();
        
        return services;
    }
    
    /// <summary>
    /// Add Push Notification Extension with fail-fast validation
    /// Throws if no provider is configured
    /// </summary>
    public static IServiceCollection AddPushNotificationExtensionWithValidation(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        services.AddPushNotificationExtension(configuration);
        
        // Validate at least one provider is configured
        var webPushSubject = configuration["VAPID_SUBJECT"];
        var webPushPublicKey = configuration["VAPID_PUBLIC_KEY"];
        var webPushPrivateKey = configuration["VAPID_PRIVATE_KEY"];
        
        var webPushConfigured = !string.IsNullOrWhiteSpace(webPushSubject) &&
                                !string.IsNullOrWhiteSpace(webPushPublicKey) &&
                                !string.IsNullOrWhiteSpace(webPushPrivateKey);
        
        if (!webPushConfigured)
        {
            throw new InvalidOperationException(
                "Push notification is not configured. " +
                "Set VAPID_SUBJECT, VAPID_PUBLIC_KEY, and VAPID_PRIVATE_KEY environment variables. " +
                "Use VapidHelper.GenerateVapidKeys() to generate new keys.");
        }
        
        return services;
    }
}
