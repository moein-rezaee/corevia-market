using CustomerService.Application.Features.Phones.Commands.Create;
using FluentValidation;

namespace CustomerService.Application.Features.Phones.Validators;

public sealed class CreatePhoneCommandValidator : AbstractValidator<CreatePhoneCommand>
{
    public CreatePhoneCommandValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty();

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
