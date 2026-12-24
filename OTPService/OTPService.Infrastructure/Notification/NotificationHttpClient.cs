using System;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OTPService.Domain.Interfaces;
using ErrorHandling.Core.Exceptions;
using ServiceDiscoveryExtension.Abstractions;

namespace OTPService.Infrastructure.Notification;

public class NotificationHttpClient : INotificationClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<NotificationHttpClient> _logger;

    public NotificationHttpClient(
        HttpClient httpClient,
        IConfiguration configuration,
        IServiceDiscoveryService? discoveryService,
        ILogger<NotificationHttpClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        if (_httpClient.BaseAddress is not null)
        {
            return;
        }

        var baseUrl = ResolveNotificationBaseUrl(configuration, discoveryService);
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            _httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        }
    }

    private string ResolveNotificationBaseUrl(IConfiguration configuration, IServiceDiscoveryService? discoveryService)
    {
        var fallbackBaseUrl = configuration["NOTIFICATION_BASE_URL"] ?? string.Empty;
        var serviceNames = GetDiscoveryServiceNames(configuration);
        var scheme = configuration["ServiceDiscovery:Services:Notification:Scheme"] ?? "http";

        try
        {
            if (discoveryService is not null && serviceNames.Count > 0)
            {
                foreach (var serviceName in serviceNames)
                {
                    var endpoint = discoveryService.ResolveOneAsync(serviceName).GetAwaiter().GetResult();
                    if (endpoint is not null && !string.IsNullOrWhiteSpace(endpoint.Address) && endpoint.Port > 0)
                    {
                        return $"{scheme}://{endpoint.Address}:{endpoint.Port}";
                    }
                }

                _logger.LogWarning("Notification discovery returned no endpoint for configured service names '{ServiceNames}'. Falling back to NOTIFICATION_BASE_URL.", string.Join(", ", serviceNames));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to resolve Notification endpoint from discovery. Falling back to NOTIFICATION_BASE_URL.");
        }

        return fallbackBaseUrl;
    }

    private static IReadOnlyList<string> GetDiscoveryServiceNames(IConfiguration configuration)
    {
        var names = new List<string>();
        AppendNames(names, configuration["ServiceDiscovery:Services:Notification:ServiceNames"]);
        AppendSingleName(names, configuration["ServiceDiscovery:Services:Notification:ServiceName"]);

        // Backward-compatible default.
        AppendSingleName(names, "notification-service");

        return names;
    }

    private static void AppendNames(List<string> names, string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
        {
            return;
        }

        foreach (var value in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            AppendSingleName(names, value);
        }
    }

    private static void AppendSingleName(List<string> names, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (!names.Contains(value, StringComparer.OrdinalIgnoreCase))
        {
            names.Add(value);
        }
    }

    public async Task SendSmsAsync(
        string phoneNumber,
        string templateKey,
        IReadOnlyList<string> parameters,
        string? pushPhoneNumber = null,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            PhoneNumber = phoneNumber,
            TemplateKey = templateKey,
            Parameters = parameters,
            PushPhoneNumber = pushPhoneNumber
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("v1/api/Notifications/Send", payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (TryMapClientError(body, out var message, out var errorCode))
                {
                    throw new BadRequestException(message, errorCode);
                }

                throw new ExternalServiceException("Notification service failed to send SMS.", response.StatusCode);
            }
        }
        catch (HttpRequestException ex)
        {
            throw new ExternalServiceException("Notification service is unavailable.", ex.StatusCode ?? HttpStatusCode.BadGateway, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ExternalServiceException(
                "Notification service request timed out.",
                HttpStatusCode.GatewayTimeout,
                innerException: ex);
        }
    }

    private static bool TryMapClientError(string body, out string message, out string errorCode)
    {
        message = string.Empty;
        errorCode = string.Empty;

        if (string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            var providerErrorCode = root.TryGetProperty("errorCode", out var ec) ? ec.GetString() : null;
            var providerErrorMessage = root.TryGetProperty("errorMessage", out var em) ? em.GetString() : null;

            if (string.Equals(providerErrorCode, "18", StringComparison.Ordinal) ||
                string.Equals(providerErrorMessage, "Invalid mobile number", StringComparison.OrdinalIgnoreCase))
            {
                message = "شماره موبایل معتبر نیست یا امکان دریافت پیامک را ندارد.";
                errorCode = "sms_destination_unavailable";
                return true;
            }
        }
        catch
        {
            // Ignore parse errors and keep default upstream mapping.
        }

        return false;
    }
}
