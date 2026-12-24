using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PushNotificationExtension.Abstractions;
using PushNotificationExtension.Core;

namespace PushNotificationExtension.WebPush;

/// <summary>
/// Web Push implementation using VAPID protocol (RFC 8292)
/// Pure .NET implementation without external dependencies
/// </summary>
public class WebPushService : IPushNotificationService
{
    private readonly WebPushOptions _options;
    private readonly PushNotificationOptions _defaultOptions;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<WebPushService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public string ProviderName => PushProviderKind.WebPush;

    public WebPushService(
        IOptions<WebPushOptions> options,
        IOptions<PushNotificationOptions> defaultOptions,
        IHttpClientFactory httpClientFactory,
        ILogger<WebPushService> logger)
    {
        _options = options.Value;
        _defaultOptions = defaultOptions.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public string GetPublicKey(string? tenantId = null)
    {
        // TODO: Support multi-tenant VAPID keys
        return _options.PublicKey;
    }

    public async Task<bool> SendAsync(
        PushSubscription subscription, 
        PushNotificationPayload payload, 
        string? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var jsonPayload = CreatePayloadJson(payload);
            
            // Encrypt payload
            var (encryptedPayload, _) = WebPushEncryption.Encrypt(
                jsonPayload,
                subscription.P256dh,
                subscription.Auth
            );
            
            // Get audience from endpoint
            var endpointUri = new Uri(subscription.Endpoint);
            var audience = $"{endpointUri.Scheme}://{endpointUri.Host}";
            
            // Create VAPID authorization header
            var authorization = VapidHelper.CreateVapidAuthorizationHeader(
                audience,
                _options.Subject,
                _options.PublicKey,
                _options.PrivateKey
            );
            
            // Send request
            using var httpClient = _httpClientFactory.CreateClient("WebPush");
            using var request = new HttpRequestMessage(HttpMethod.Post, subscription.Endpoint);
            
            request.Headers.Add("Authorization", authorization);
            request.Headers.Add("TTL", (payload.Ttl ?? _defaultOptions.DefaultTtl).ToString());
            request.Headers.Add("Urgency", payload.Urgency);
            
            request.Content = new ByteArrayContent(encryptedPayload);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            request.Content.Headers.Add("Content-Encoding", "aes128gcm");
            
            var response = await httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Push notification sent to endpoint: {Endpoint}", 
                    TruncateEndpoint(subscription.Endpoint)
                );
                return true;
            }
            
            if (response.StatusCode == HttpStatusCode.Gone || 
                response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning(
                    "Subscription expired or invalid (HTTP {StatusCode}): {Endpoint}",
                    (int)response.StatusCode,
                    TruncateEndpoint(subscription.Endpoint)
                );
                return false;
            }
            
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Push notification failed. Status: {StatusCode}, Response: {Response}",
                response.StatusCode,
                responseBody
            );
            
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending push notification to {Endpoint}", 
                TruncateEndpoint(subscription.Endpoint));
            return false;
        }
    }

    public async Task<PushSendResult> SendBatchAsync(
        IEnumerable<PushSubscription> subscriptions, 
        PushNotificationPayload payload, 
        string? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var subscriptionList = subscriptions.ToList();
        
        if (subscriptionList.Count == 0)
        {
            return new PushSendResult
            {
                Success = true,
                SentCount = 0,
                FailedCount = 0
            };
        }
        
        var tasks = subscriptionList.Select(async sub =>
        {
            var success = await SendAsync(sub, payload, tenantId, cancellationToken);
            return (sub.Endpoint, success);
        });

        var results = await Task.WhenAll(tasks);
        
        var endpointResults = results.ToDictionary(r => r.Endpoint, r => r.success);
        var successCount = results.Count(r => r.success);
        var failedCount = results.Length - successCount;

        _logger.LogInformation(
            "Batch push completed: {Success}/{Total} successful",
            successCount, results.Length
        );

        return new PushSendResult
        {
            Success = successCount > 0,
            SentCount = successCount,
            FailedCount = failedCount,
            EndpointResults = endpointResults
        };
    }

    private string CreatePayloadJson(PushNotificationPayload payload)
    {
        var notificationData = new Dictionary<string, object?>
        {
            ["title"] = payload.Title,
            ["body"] = payload.Body,
            ["icon"] = payload.Icon ?? _defaultOptions.DefaultIcon ?? "/icons/icon-192x192.svg",
            ["badge"] = payload.Badge ?? _defaultOptions.DefaultBadge ?? "/icons/icon-72x72.svg",
            ["tag"] = payload.Tag,
            ["requireInteraction"] = payload.RequireInteraction,
            ["renotify"] = payload.Renotify,
            ["data"] = new Dictionary<string, object?>
            {
                ["url"] = payload.Url ?? "/",
                ["category"] = payload.Category
            }
        };

        if (payload.Image != null)
        {
            notificationData["image"] = payload.Image;
        }

        if (payload.Actions != null && payload.Actions.Count > 0)
        {
            notificationData["actions"] = payload.Actions.Select(a => new
            {
                action = a.Action,
                title = a.Title,
                icon = a.Icon
            }).ToList();
        }

        if (payload.Vibrate)
        {
            notificationData["vibrate"] = new[] { 100, 50, 100 };
        }

        if (payload.Data != null)
        {
            var existingData = (Dictionary<string, object?>)notificationData["data"]!;
            foreach (var kvp in payload.Data)
            {
                existingData[kvp.Key] = kvp.Value;
            }
        }

        return JsonSerializer.Serialize(notificationData, _jsonOptions);
    }
    
    private static string TruncateEndpoint(string endpoint) 
        => endpoint.Length > 50 ? endpoint[..50] + "..." : endpoint;
}
