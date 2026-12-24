using System.Threading.Channels;
using OTPService.Domain.Interfaces;
using OTPService.Domain.Models;

namespace OTPService.Infrastructure.Notification;

public sealed class OtpNotificationQueue : IOtpNotificationQueue
{
    private const int Capacity = 256;

    private readonly Channel<OtpNotificationMessage> _channel =
        Channel.CreateBounded<OtpNotificationMessage>(new BoundedChannelOptions(Capacity)
        {
            SingleReader = false,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait,
            AllowSynchronousContinuations = false
        });

    public bool TryEnqueue(OtpNotificationMessage message)
        => _channel.Writer.TryWrite(message);

    public ValueTask<OtpNotificationMessage> DequeueAsync(CancellationToken cancellationToken = default)
        => _channel.Reader.ReadAsync(cancellationToken);
}
