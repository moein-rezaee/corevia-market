using CustomerService.Application.Features.Cities.Commands.Update;
using FluentValidation;

namespace CustomerService.Application.Features.Cities.Validators;

public sealed class UpdateCityCommandValidator : AbstractValidator<UpdateCityCommand>
{
    public UpdateCityCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ProvinceId)
            .NotEmpty();
        RuleFor(x => x.CountryId)
            .NotEmpty();
    }
}
