using CustomerService.Application.Features.Categories.Queries.GetById;
using FluentValidation;

namespace CustomerService.Application.Features.Categories.Validators;

public sealed class GetCategoryByIdQueryValidator : AbstractValidator<GetCategoryByIdQuery>
{
    public GetCategoryByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();
    }
}
