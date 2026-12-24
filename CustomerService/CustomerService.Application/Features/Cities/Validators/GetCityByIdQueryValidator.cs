using CustomerService.Application.Features.Cities.Queries.GetById;
using FluentValidation;

namespace CustomerService.Application.Features.Cities.Validators;

public sealed class GetCityByIdQueryValidator : AbstractValidator<GetCityByIdQuery>
{
    public GetCityByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
