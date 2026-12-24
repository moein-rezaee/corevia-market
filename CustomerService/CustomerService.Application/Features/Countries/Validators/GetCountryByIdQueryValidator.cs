using CustomerService.Application.Features.Countries.Queries.GetById;
using FluentValidation;

namespace CustomerService.Application.Features.Countries.Validators;

public sealed class GetCountryByIdQueryValidator : AbstractValidator<GetCountryByIdQuery>
{
    public GetCountryByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
