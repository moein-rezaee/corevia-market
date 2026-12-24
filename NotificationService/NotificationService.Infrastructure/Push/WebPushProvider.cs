using Microsoft.Extensions.Logging;
using PushNotificationExtension.Abstractions;
using DomainEntities = NotificationService.Domain.Entities;
using DomainPorts = NotificationService.Domain.Ports;

namespace NotificationService.Infrastructure.Push;

/// <summary>
/// Web Push provider that uses the shared PushNotificationExtension.
/// This adapter bridges the Domain's IPushNotificationProvider with the shared extension.
/// </summary>
public class WebPushProvider : DomainPorts.IPushNotificationProvider
{
    private readonly IPushNotificationServiceFactory _pushServiceFactory;
    private readonly DomainPorts.IPushSubscriptionRepository _subscriptionRepository;
    private readonly ILogger<WebPushProvider> _logger;

    public WebPushProvider(
        IPushNotificationServiceFactory pushServiceFactory,
        DomainPorts.IPushSubscriptionRepository subscriptionRepository,
        ILogger<WebPushProvider> logger)
    {
        _pushServiceFactory = pushServiceFactory;
        _subscriptionRepository = subscriptionRepository;
        _logger = logger;
    }

    /// <inheritdoc />
    public string GetPublicKey()
    {
        var pushService = _pushServiceFactory.GetDefault();
        return pushService.GetPublicKey();
    }

    /// <inheritdoc />
    public async Task<bool> SendAsync(
        DomainEntities.PushSubscription subscription, 
        DomainEntities.PushNotificationPayload payload, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            var pushService = _pushServiceFactory.GetDefault();
            
            // Convert domain subscription to shared subscription
            var sharedSubscription = ToSharedSubscription(subscription);
            
            // Convert domain payload to shared payload
            var sharedPayload = ToSharedPayload(payload);
            
            var success = await pushService.SendAsync(sharedSubscription, sharedPayload, cancellationToken: cancellationToken);
            
            if (success)
            {
                // Update last used time
                subscription.LastUsedAt = DateTime.UtcNow;
                await _subscriptionRepository.UpdateAsync(subscription, cancellationToken);

                _logger.LogInformation(
                    "Push notification sent to endpoint: {Endpoint}", 
                    subscription.Endpoint[..Math.Min(50, subscription.Endpoint.Length)]
                );
            }
            else
            {
                // Subscription might be invalid/expired - deactivate it
                _logger.LogWarning(
                    "Push notification failed, deactivating subscription: {Endpoint}",
                    subscription.Endpoint[..Math.Min(50, subscription.Endpoint.Length)]
                );
                
                subscription.IsActive = false;
                await _subscriptionRepository.UpdateAsync(subscription, cancellationToken);
            }
            
            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending push notification to {Endpoint}", 
                subscription.Endpoint[..Math.Min(50, subscription.Endpoint.Length)]);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, bool>> SendBatchAsync(
        IEnumerable<DomainEntities.PushSubscription> subscriptions, 
        DomainEntities.PushNotificationPayload payload, 
        CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, bool>();
        var tasks = new List<Task<(string Endpoint, bool Success)>>();

        foreach (var subscription in subscriptions)
        {
            tasks.Add(SendWithResultAsync(subscription, payload, cancellationToken));
        }

        var completed = await Task.WhenAll(tasks);
        
        foreach (var (endpoint, success) in completed)
        {
            results[endpoint] = success;
        }

        var successCount = results.Count(r => r.Value);
        _logger.LogInformation(
            "Batch push completed: {Success}/{Total} successful",
            successCount, results.Count
        );

        return results;
    }

    /// <inheritdoc />
    public async Task<int> SendToUserAsync(
        Guid userId, 
        DomainEntities.PushNotificationPayload payload, 
        CancellationToken cancellationToken = default)
    {
        var subscriptions = await _subscriptionRepository.GetByUserIdAsync(userId, cancellationToken);
        var activeSubscriptions = subscriptions.Where(s => s.IsActive).ToList();

        if (activeSubscriptions.Count == 0)
        {
            _logger.LogDebug("No active subscriptions found for user {UserId}", userId);
            return 0;
        }

        var results = await SendBatchAsync(activeSubscriptions, payload, cancellationToken);
        return results.Count(r => r.Value);
    }

    public async Task<int> SendToPhoneNumberAsync(
        string phoneNumber,
        DomainEntities.PushNotificationPayload payload,
        CancellationToken cancellationToken = default)
    {
        var subscriptions = await _subscriptionRepository.GetByPhoneNumberAsync(phoneNumber, cancellationToken);
        var activeSubscriptions = subscriptions.Where(s => s.IsActive).ToList();
        if (activeSubscriptions.Count == 0)
        {
            _logger.LogDebug("No active subscriptions found for phone number");
            return 0;
        }

        var results = await SendBatchAsync(activeSubscriptions, payload, cancellationToken);
        return results.Count(r => r.Value);
    }

    /// <inheritdoc />
    public async Task<int> BroadcastAsync(
        DomainEntities.PushNotificationPayload payload, 
        CancellationToken cancellationToken = default)
    {
        var allSubscriptions = await _subscriptionRepository.GetAllActiveAsync(cancellationToken);
        var subscriptionList = allSubscriptions.ToList();

        if (subscriptionList.Count == 0)
        {
            _logger.LogDebug("No active subscriptions found for broadcast");
            return 0;
        }

        _logger.LogInformation("Broadcasting push notification to {Count} subscriptions", subscriptionList.Count);

        var results = await SendBatchAsync(subscriptionList, payload, cancellationToken);
        return results.Count(r => r.Value);
    }

    private async Task<(string Endpoint, bool Success)> SendWithResultAsync(
        DomainEntities.PushSubscription subscription, 
        DomainEntities.PushNotificationPayload payload,
        CancellationToken cancellationToken)
    {
        var success = await SendAsync(subscription, payload, cancellationToken);
        return (subscription.Endpoint, success);
    }

    private static PushSubscription ToSharedSubscription(DomainEntities.PushSubscription subscription)
    {
        return new PushSubscription
        {
            Endpoint = subscription.Endpoint,
            P256dh = subscription.P256dh,
            Auth = subscription.Auth,
            ExpirationTime = subscription.ExpirationTime
        };
    }

    private static PushNotificationPayload ToSharedPayload(DomainEntities.PushNotificationPayload payload)
    {
        var sharedPayload = new PushNotificationPayload
        {
            Title = payload.Title,
            Body = payload.Body,
            Icon = payload.Icon,
            Badge = payload.Badge,
            Image = payload.Image,
            Tag = payload.Tag,
            Url = payload.Url,
            Category = payload.Category,
            Urgency = payload.Urgency,
            Ttl = payload.Ttl,
            RequireInteraction = payload.RequireInteraction,
            Renotify = payload.Renotify,
            Vibrate = payload.Vibrate,
            Data = payload.Data
        };

        if (payload.Actions != null && payload.Actions.Count > 0)
        {
            sharedPayload.Actions = payload.Actions
                .Select(a => new NotificationAction
                {
                    Action = a.Action,
                    Title = a.Title,
                    Icon = a.Icon
                })
                .ToList();
        }

        return sharedPayload;
    }
}
