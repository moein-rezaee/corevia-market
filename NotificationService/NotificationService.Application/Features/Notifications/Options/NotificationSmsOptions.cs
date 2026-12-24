namespace NotificationService.Application.Features.Notifications.Options;

public class NotificationSmsOptions
{
    public const string SectionName = "NotificationSms";

    public Dictionary<string, string> Templates { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
