using CustomerService.Application.Features.Phones.Commands.Update;
using FluentValidation;

namespace CustomerService.Application.Features.Phones.Validators;

public sealed class UpdatePhoneCommandValidator : AbstractValidator<UpdatePhoneCommand>
{
    public UpdatePhoneCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .When(x => x.CustomerId.HasValue);

        RuleFor(x => x.Number)
            .NotEmpty()
            .MaximumLength(32)
            .Matches(@"^\+?[0-9]{6,15}$").WithMessage("Phone number format is invalid.");

        RuleFor(x => x.Description)
            .MaximumLength(256)
            .When(x => !string.IsNullOrWhiteSpace(x.Description));

        // Type is enum?; absence is allowed; no string rules needed
    }
}
