using CustomerService.Application.Features.Cities.Commands.Create;
using FluentValidation;

namespace CustomerService.Application.Features.Cities.Validators;

public sealed class CreateCityCommandValidator : AbstractValidator<CreateCityCommand>
{
    public CreateCityCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ProvinceId)
            .NotEmpty();
        RuleFor(x => x.CountryId)
            .NotEmpty();
    }
}
