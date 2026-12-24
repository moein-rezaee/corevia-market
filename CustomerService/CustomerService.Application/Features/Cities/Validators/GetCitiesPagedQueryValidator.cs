using CustomerService.Application.Features.Cities.Queries.GetPaged;
using FluentValidation;

namespace CustomerService.Application.Features.Cities.Validators;

public sealed class GetCitiesPagedQueryValidator : AbstractValidator<GetCitiesPagedQuery>
{
    public GetCitiesPagedQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.")
            .WithErrorCode("InvalidPageNumber");
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.")
            .WithErrorCode("InvalidPageSize");
    }
}
