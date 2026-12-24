using CustomerService.Application.Features.Provinces.Queries.GetPaged;
using FluentValidation;

namespace CustomerService.Application.Features.Provinces.Validators;

public sealed class GetProvincesPagedQueryValidator : AbstractValidator<GetProvincesPagedQuery>
{
    public GetProvincesPagedQueryValidator()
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
