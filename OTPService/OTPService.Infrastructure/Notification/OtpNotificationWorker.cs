using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OTPService.Domain.Interfaces;
using OTPService.Domain.Models;

namespace OTPService.Infrastructure.Notification;

public sealed class OtpNotificationWorker : BackgroundService
{
    private const int WorkerCount = 4;

    private readonly IOtpNotificationQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OtpNotificationWorker> _logger;

    public OtpNotificationWorker(
        IOtpNotificationQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<OtpNotificationWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "OTP notification dispatcher started with {WorkerCount} workers.",
            WorkerCount);

        var workers = Enumerable.Range(0, WorkerCount)
            .Select(_ => ConsumeAsync(stoppingToken))
            .ToArray();

        return Task.WhenAll(workers);
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            OtpNotificationMessage message;
            try
            {
                message = await _queue.DequeueAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }

            await DeliverAsync(message, stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task DeliverAsync(OtpNotificationMessage message, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var notificationClient = scope.ServiceProvider.GetRequiredService<INotificationClient>();

            await notificationClient.SendSmsAsync(
                message.PhoneNumber,
                message.TemplateKey,
                message.Parameters,
                message.PushPhoneNumber,
                stoppingToken).ConfigureAwait(false);

            _logger.LogInformation(
                "Queued OTP notification delivered through NotificationService using template {TemplateKey}.",
                message.TemplateKey);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Application shutdown cancels in-flight provider requests without
            // turning an expected stop into a delivery error.
        }
        catch (Exception ex)
        {
            // The API request has already been accepted. Keep the failure
            // observable without exposing phone numbers or OTP values in logs.
            _logger.LogError(
                ex,
                "Queued OTP notification delivery failed for template {TemplateKey}.",
                message.TemplateKey);
        }
    }
}
