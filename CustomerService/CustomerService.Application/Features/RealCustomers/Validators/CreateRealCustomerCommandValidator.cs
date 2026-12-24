using CustomerService.Application.Features.RealCustomers.Commands.Create;
using FluentValidation;

namespace CustomerService.Application.Features.RealCustomers.Validators;

public sealed class CreateRealCustomerCommandValidator : AbstractValidator<CreateRealCustomerCommand>
{
    public CreateRealCustomerCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(200)
            .Matches(PersianNameRules.Pattern)
            .WithMessage(PersianNameRules.Message);

        RuleFor(x => x.LastName)
            .MaximumLength(200)
            .Matches(PersianNameRules.Pattern)
            .WithMessage(PersianNameRules.Message)
            .When(x => !string.IsNullOrWhiteSpace(x.LastName));

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(20)
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

        RuleFor(x => x.NationalId)
            .Matches(@"^[0-9]{10}$").WithMessage("National ID must contain exactly 10 digits.")
            .When(x => !string.IsNullOrWhiteSpace(x.NationalId));

        RuleFor(x => x.Email)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
