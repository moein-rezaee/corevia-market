using CustomerService.Application.Features.Countries.Commands.Create;
using FluentValidation;

namespace CustomerService.Application.Features.Countries.Validators;

public sealed class CreateCountryCommandValidator : AbstractValidator<CreateCountryCommand>
{
    public CreateCountryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.IsoCode)
            .Matches(@"^[A-Za-z]{2,3}$").WithMessage("ISO code must contain 2 or 3 letters.")
            .When(x => !string.IsNullOrWhiteSpace(x.IsoCode));
    }
}
