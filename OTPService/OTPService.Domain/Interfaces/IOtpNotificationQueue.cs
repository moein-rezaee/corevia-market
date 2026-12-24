using OTPService.Domain.Models;

namespace OTPService.Domain.Interfaces;

public interface IOtpNotificationQueue
{
    bool TryEnqueue(OtpNotificationMessage message);
    ValueTask<OtpNotificationMessage> DequeueAsync(CancellationToken cancellationToken = default);
}
