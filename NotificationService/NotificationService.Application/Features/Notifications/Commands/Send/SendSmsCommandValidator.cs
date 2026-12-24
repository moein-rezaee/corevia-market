using FluentValidation;

namespace NotificationService.Application.Features.Notifications.Commands.Send;

public class SendSmsCommandValidator : AbstractValidator<SendSmsCommand>
{
    public SendSmsCommandValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Matches(@"^09\d{9}$")
            .WithMessage("Phone number must follow the Iranian mobile format (09xxxxxxxxx).");

        RuleFor(x => x.TemplateKey)
            .NotEmpty()
            .MaximumLength(64);

        RuleFor(x => x.Parameters)
            .NotNull()
            .Must(parameters => parameters.Count > 0)
            .WithMessage("At least one template parameter is required.");

        RuleForEach(x => x.Parameters)
            .NotEmpty()
            .MaximumLength(200);
    }
}
