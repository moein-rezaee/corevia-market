using CustomerService.Application.Features.Provinces.Commands.Create;
using FluentValidation;

namespace CustomerService.Application.Features.Provinces.Validators;

public sealed class CreateProvinceCommandValidator : AbstractValidator<CreateProvinceCommand>
{
    public CreateProvinceCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CountryId)
            .NotEmpty();
        RuleFor(x => x.Code)
            .MaximumLength(10)
            .When(x => !string.IsNullOrWhiteSpace(x.Code));
    }
}
