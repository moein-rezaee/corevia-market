namespace NotificationService.Application.Features.Notifications.Options;

public sealed class NotificationPushOptions
{
    public const string SectionName = "NotificationPush";

    public Dictionary<string, NotificationPushTemplate> Templates { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}

public sealed class NotificationPushTemplate
{
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string? Url { get; set; }
}
