using CustomerService.Application.Features.Provinces.Queries.GetByCountry;
using FluentValidation;

namespace CustomerService.Application.Features.Provinces.Validators;

public sealed class GetProvincesByCountryQueryValidator : AbstractValidator<GetProvincesByCountryQuery>
{
    public GetProvincesByCountryQueryValidator()
    {
        RuleFor(x => x.CountryId)
            .NotEmpty()
            .WithMessage("countryId is required.")
            .WithErrorCode("InvalidCountryId");
    }
}
