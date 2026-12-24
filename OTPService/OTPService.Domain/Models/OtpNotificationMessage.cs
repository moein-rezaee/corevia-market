namespace OTPService.Domain.Models;

public sealed record OtpNotificationMessage(
    string PhoneNumber,
    string TemplateKey,
    IReadOnlyList<string> Parameters,
    string? PushPhoneNumber);
