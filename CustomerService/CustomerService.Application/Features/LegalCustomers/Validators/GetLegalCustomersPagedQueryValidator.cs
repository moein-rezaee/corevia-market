using CustomerService.Application.Common.Sorting;
using CustomerService.Application.Features.LegalCustomers.Queries.GetPaged;
using FluentValidation;

namespace CustomerService.Application.Features.LegalCustomers.Validators;

public sealed class GetLegalCustomersPagedQueryValidator : AbstractValidator<GetLegalCustomersPagedQuery>
{
    public GetLegalCustomersPagedQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.")
            .WithErrorCode("InvalidPageNumber");
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.")
            .WithErrorCode("InvalidPageSize");
        RuleFor(x => x.Phone).MaximumLength(64);
        RuleFor(x => x.Code).MaximumLength(64);
        RuleFor(x => x.EconomicCode).MaximumLength(64);
        RuleFor(x => x.CompanyName).MaximumLength(200);
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.SortBy).IsInEnum();
        RuleFor(x => x.SortDirection).IsInEnum();
    }
}
