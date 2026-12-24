using CustomerService.Application.Features.Countries.Commands.Update;
using FluentValidation;

namespace CustomerService.Application.Features.Countries.Validators;

public sealed class UpdateCountryCommandValidator : AbstractValidator<UpdateCountryCommand>
{
    public UpdateCountryCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.IsoCode)
            .Matches(@"^[A-Za-z]{2,3}$").WithMessage("ISO code must contain 2 or 3 letters.")
            .When(x => !string.IsNullOrWhiteSpace(x.IsoCode));
    }
}
