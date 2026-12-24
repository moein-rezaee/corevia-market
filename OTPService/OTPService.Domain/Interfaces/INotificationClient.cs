namespace OTPService.Domain.Interfaces;

public interface INotificationClient
{
    Task SendSmsAsync(
        string phoneNumber,
        string templateKey,
        IReadOnlyList<string> parameters,
        string? pushPhoneNumber = null,
        CancellationToken cancellationToken = default);
}
