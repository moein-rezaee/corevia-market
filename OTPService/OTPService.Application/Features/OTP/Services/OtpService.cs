using System;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;
using CacheExtension.Abstractions;
using ErrorHandling.Core.Exceptions;
using OTPService.Domain.Interfaces;
using OTPService.Domain.Models;
using Microsoft.Extensions.Options;
using OTPService.Application.Features.OTP.Options;

namespace OTPService.Application.Features.OTP.Services;

public class OtpService : IOtpService
{
    private readonly ICacheService _cacheService;
    private readonly IOtpNotificationQueue _notificationQueue;
    private readonly int _codeLength;
    private readonly int _expiryMinutes;
    private readonly string _notificationTemplateKey;

    public OtpService(
        ICacheService cacheService,
        IOtpNotificationQueue notificationQueue,
        IOptions<OtpOptions> options)
    {
        _cacheService = cacheService;
        _notificationQueue = notificationQueue;
        var cfg = options.Value;
        _codeLength = cfg.CodeLength > 0 ? cfg.CodeLength : 5;
        _expiryMinutes = cfg.ExpiryMinutes > 0 ? cfg.ExpiryMinutes : 2;
        _notificationTemplateKey = string.IsNullOrWhiteSpace(cfg.NotificationTemplateKey)
            ? "Otp"
            : cfg.NotificationTemplateKey;
    }

    public async Task<string> GenerateCodeAsync(string phoneNumber)
    {
        var code = GenerateRandomCode();
        await _cacheService.SetEncryptedAsync($"otp:{phoneNumber}", code, TimeSpan.FromMinutes(_expiryMinutes));
        return code;
    }

    public async Task<bool> ValidateCodeAsync(string phoneNumber, string code)
    {
        var storedCode = await _cacheService.GetDecryptedAsync<string>($"otp:{phoneNumber}");
        return storedCode == code;
    }

    public async Task SendCodeAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var lockKey = $"otp:send-lock:{phoneNumber}";
        var codeKey = $"otp:{phoneNumber}";
        var canSend = await _cacheService.TrySetAsync(
            lockKey,
            true,
            TimeSpan.FromSeconds(60),
            cancellationToken);
        if (!canSend)
        {
            throw new BadRequestException(
                "لطفاً قبل از درخواست مجدد کمی صبر کنید.",
                "otp_rate_limited");
        }

        var code = await GenerateCodeAsync(phoneNumber);

        var queued = _notificationQueue.TryEnqueue(new OtpNotificationMessage(
            phoneNumber,
            _notificationTemplateKey,
            new[] { code },
            phoneNumber));

        if (queued)
        {
            return;
        }

        // Do not leave a code and cooldown behind when the service cannot accept
        // the notification. The caller can retry immediately in this case.
        await _cacheService.RemoveAsync(codeKey, CancellationToken.None);
        await _cacheService.RemoveAsync(lockKey, CancellationToken.None);
        throw new ExternalServiceException(
            "OTP notification queue is unavailable.",
            HttpStatusCode.ServiceUnavailable,
            "otp_notification_queue_unavailable");
    }

    private string GenerateRandomCode()
    {
        var min = (int)Math.Pow(10, _codeLength - 1);
        var maxExclusive = (int)Math.Pow(10, _codeLength);
        return RandomNumberGenerator.GetInt32(min, maxExclusive).ToString();
    }
}
