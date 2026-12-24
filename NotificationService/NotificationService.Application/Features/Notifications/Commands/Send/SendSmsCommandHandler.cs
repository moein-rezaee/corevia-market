using System;
using System.Net;
using System.Globalization;
using ErrorHandling.Core.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotificationService.Application.Features.Notifications.Options;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Ports;
using SmsExtension.Abstractions;
using SmsExtension.Core;

namespace NotificationService.Application.Features.Notifications.Commands.Send;

public class SendSmsCommandHandler(
    ISmsProvider smsProvider,
    IOptions<NotificationSmsOptions> notificationSmsOptions,
    IOptions<NotificationPushOptions> notificationPushOptions,
    IPushNotificationProvider pushProvider,
    ILogger<SendSmsCommandHandler> logger) : IRequestHandler<SendSmsCommand, SmsResult>
{
    private readonly ISmsProvider _smsProvider = smsProvider;
    private readonly NotificationSmsOptions _notificationSmsOptions = notificationSmsOptions.Value;
    private readonly NotificationPushOptions _notificationPushOptions = notificationPushOptions.Value;
    private readonly IPushNotificationProvider _pushProvider = pushProvider;
    private readonly ILogger<SendSmsCommandHandler> _logger = logger;

    public async Task<SmsResult> Handle(SendSmsCommand request, CancellationToken cancellationToken)
    {
        try
        {
            if (!_notificationSmsOptions.Templates.TryGetValue(request.TemplateKey, out var templateId)
                || string.IsNullOrWhiteSpace(templateId))
            {
                return SmsResult.Fail(
                    errorMessage: $"Notification template '{request.TemplateKey}' is not configured.",
                    errorCode: "template_not_configured");
            }

            var result = await _smsProvider.SendAsync(new SmsMessage
            {
                Mobile = request.PhoneNumber,
                TemplateId = templateId,
                TemplateParameters = request.Parameters
            }, cancellationToken);

            if (result.Success && (request.PushUserId is Guid || !string.IsNullOrWhiteSpace(request.PushPhoneNumber)))
            {
                await SendPushBestEffortAsync(request, cancellationToken).ConfigureAwait(false);
            }

            return result;
        }
        catch (ExternalServiceException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ExternalServiceException("Notification provider is unavailable.", HttpStatusCode.BadGateway, innerException: ex);
        }
    }

    private async Task SendPushBestEffortAsync(SendSmsCommand request, CancellationToken cancellationToken)
    {
        if (!_notificationPushOptions.Templates.TryGetValue(request.TemplateKey, out var template) ||
            string.IsNullOrWhiteSpace(template.Title) || string.IsNullOrWhiteSpace(template.Body))
        {
            _logger.LogWarning(
                "SMS succeeded but no push template is configured for {TemplateKey}.",
                request.TemplateKey);
            return;
        }

        try
        {
            var body = string.Format(
                CultureInfo.InvariantCulture,
                template.Body,
                request.Parameters.Cast<object>().ToArray());

            var payload = new PushNotificationPayload
            {
                    Title = template.Title,
                    Body = body,
                    Category = template.Category,
                    Url = template.Url,
                    Icon = "/icons/icon-192.png",
                    Badge = "/icons/icon-192.png",
                    Data = string.Equals(request.TemplateKey, "Otp", StringComparison.OrdinalIgnoreCase)
                        ? new Dictionary<string, object>
                        {
                            ["type"] = "otp",
                            ["code"] = request.Parameters.FirstOrDefault() ?? string.Empty
                        }
                        : null
            };
            var sent = request.PushUserId is Guid pushUserId
                ? await _pushProvider.SendToUserAsync(pushUserId, payload, cancellationToken).ConfigureAwait(false)
                : await _pushProvider.SendToPhoneNumberAsync(request.PushPhoneNumber!, payload, cancellationToken).ConfigureAwait(false);

            if (sent == 0)
            {
                _logger.LogInformation(
                    "SMS succeeded but no active push subscription was found for user {UserId}.",
                    request.PushUserId?.ToString() ?? "phone-targeted");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "SMS succeeded but push notification failed for user {UserId} and template {TemplateKey}.",
                request.PushUserId?.ToString() ?? "phone-targeted",
                request.TemplateKey);
        }
    }
}
