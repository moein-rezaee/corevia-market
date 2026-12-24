using CustomerService.Application.Features.Provinces.Queries.GetById;
using FluentValidation;

namespace CustomerService.Application.Features.Provinces.Validators;

public sealed class GetProvinceByIdQueryValidator : AbstractValidator<GetProvinceByIdQuery>
{
    public GetProvinceByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
