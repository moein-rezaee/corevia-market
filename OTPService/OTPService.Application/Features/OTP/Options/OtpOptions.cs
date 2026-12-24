namespace OTPService.Application.Features.OTP.Options;

public class OtpOptions
{
    public int CodeLength { get; set; } = 5;
    public int ExpiryMinutes { get; set; } = 2;
    public string NotificationTemplateKey { get; set; } = "Otp";
}
