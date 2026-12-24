using MediatR;
using SmsExtension.Core;
using System;

namespace NotificationService.Application.Features.Notifications.Commands.Send;

public record SendSmsCommand : IRequest<SmsResult>
{
    public string PhoneNumber { get; init; } = default!;
    public string TemplateKey { get; init; } = default!;
    public IReadOnlyList<string> Parameters { get; init; } = Array.Empty<string>();
    public Guid? PushUserId { get; init; }
    public string? PushPhoneNumber { get; init; }
}
