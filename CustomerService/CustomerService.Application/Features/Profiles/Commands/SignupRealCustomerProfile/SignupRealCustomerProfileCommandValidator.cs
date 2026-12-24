using CustomerService.Application.Features.RealCustomers.Validators;
using FluentValidation;

namespace CustomerService.Application.Features.Profiles.Commands.SignupRealCustomerProfile;

public sealed class SignupRealCustomerProfileCommandValidator : AbstractValidator<SignupRealCustomerProfileCommand>
{
    public SignupRealCustomerProfileCommandValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty();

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

        RuleFor(x => x.NationalId)
            .Matches(@"^[0-9]{10}$").WithMessage("National ID must contain exactly 10 digits.")
            .When(x => !string.IsNullOrWhiteSpace(x.NationalId));

        RuleFor(x => x.Email)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.ProvinceId)
            .NotEmpty();

        RuleFor(x => x.CityId)
            .NotEmpty();

        RuleFor(x => x.AddressTitle)
            .NotEmpty()
            .MaximumLength(128);

        RuleFor(x => x.Address)
            .NotEmpty()
            .MaximumLength(512);

        RuleFor(x => x.PostalCode)
            .Matches(@"^[0-9]{5,10}$").WithMessage("Postal code must contain 5 to 10 digits.")
            .When(x => !string.IsNullOrWhiteSpace(x.PostalCode));

        RuleFor(x => x.Description)
            .MaximumLength(512)
            .When(x => !string.IsNullOrWhiteSpace(x.Description));
    }
}
