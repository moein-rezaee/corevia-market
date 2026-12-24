using CustomerService.Application.Features.Phones.Queries.GetPaged;
using FluentValidation;

namespace CustomerService.Application.Features.Phones.Validators;

public sealed class GetPhonesPagedQueryValidator : AbstractValidator<GetPhonesPagedQuery>
{
    public GetPhonesPagedQueryValidator()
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
