using CustomerService.Application.Features.Cities.Queries.GetByProvince;
using FluentValidation;

namespace CustomerService.Application.Features.Cities.Validators;

public sealed class GetCitiesByProvinceQueryValidator : AbstractValidator<GetCitiesByProvinceQuery>
{
    public GetCitiesByProvinceQueryValidator()
    {
        RuleFor(x => x.ProvinceId)
            .NotEmpty();
    }
}
