using CustomerService.Application.Features.LegalCustomers.Commands.Update;
using FluentValidation;

namespace CustomerService.Application.Features.LegalCustomers.Validators;

public sealed class UpdateLegalCustomerCommandValidator : AbstractValidator<UpdateLegalCustomerCommand>
{
    public UpdateLegalCustomerCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.CompanyName)
            .NotEmpty()
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Company name cannot be blank.")
            .MaximumLength(200);

        RuleFor(x => x.EconomicCode)
            .Matches(@"^[0-9A-Za-z-]{5,20}$").WithMessage("Economic code format is invalid.")
            .When(x => !string.IsNullOrWhiteSpace(x.EconomicCode));

        RuleFor(x => x.Email)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
