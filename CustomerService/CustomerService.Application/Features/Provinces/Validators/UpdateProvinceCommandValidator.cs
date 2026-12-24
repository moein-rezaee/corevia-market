using CustomerService.Application.Features.Provinces.Commands.Update;
using FluentValidation;

namespace CustomerService.Application.Features.Provinces.Validators;

public sealed class UpdateProvinceCommandValidator : AbstractValidator<UpdateProvinceCommand>
{
    public UpdateProvinceCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CountryId)
            .NotEmpty();
        RuleFor(x => x.Code)
            .MaximumLength(10)
            .When(x => !string.IsNullOrWhiteSpace(x.Code));
    }
}
