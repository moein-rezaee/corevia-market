namespace SmsExtension.Core;

public class SmsMessage
{
    public string Mobile { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? TemplateId { get; set; }
    public IReadOnlyList<string>? TemplateParameters { get; set; }
    public DateTimeOffset? ScheduleAt { get; set; }
}
